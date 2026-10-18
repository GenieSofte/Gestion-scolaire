using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>État d'une section de la Fiche Élève (RAPPORT.md §106) : jamais « vide » par défaut. Avant, une panne de lecture et une absence de données donnaient le même texte
/// (« Aucun tuteur enregistré »), et rien n'indiquait un chargement en cours.</summary>
public enum EtatSection
{
    Chargement,
    Vide,
    Erreur,
    Donnees,
}

/// <summary>Ce que <c>SectionEtatView</c> affiche d'une section : chargement, vide, erreur avec « Réessayer ». Non générique, pour que la vue ne dépende pas du type de données.</summary>
public interface ISectionFiche : INotifyPropertyChanged
{
    EtatSection Etat { get; }
    bool EstChargement { get; }
    bool EstVide { get; }
    bool AErreur { get; }
    bool ADonnees { get; }
    string MessageVide { get; }
    string? MessageErreur { get; }
    IAsyncRelayCommand ReessayerCommand { get; }
}

/// <summary>Une section de la fiche qui se charge, se vide ou échoue INDÉPENDAMMENT des autres : une panne de lecture des notes ne vide plus les finances.
/// Aucun détail technique n'est affiché : en cas d'échec, seul le message propre à la section (« Les notes de X n'ont pas pu être chargées. ») est montré.</summary>
public sealed class SectionFiche<T> : ObservableObject, ISectionFiche where T : class
{
    private readonly Func<CancellationToken, Task<T>> _chargeur;
    private readonly Func<T, bool> _estVide;
    private readonly Func<string> _messageVide;
    private readonly Func<string> _messageErreur;
    private bool _dejaDemandee;
    private int _generation;

    private T? _donnees;
    private EtatSection _etat = EtatSection.Chargement;
    private string? _messageErreurCourant;

    public SectionFiche(Func<CancellationToken, Task<T>> chargeur, Func<string> messageVide, Func<string> messageErreur, Func<T, bool>? estVide = null)
    {
        _chargeur = chargeur;
        _messageVide = messageVide;
        _messageErreur = messageErreur;
        _estVide = estVide ?? (_ => false);
        ReessayerCommand = new AsyncRelayCommand(ChargerAsync, () => _etat != EtatSection.Chargement);
    }

    public T? Donnees
    {
        get => _donnees;
        private set => SetProperty(ref _donnees, value);
    }

    public EtatSection Etat
    {
        get => _etat;
        private set
        {
            if (!SetProperty(ref _etat, value))
            {
                return;
            }

            OnPropertyChanged(nameof(EstChargement));
            OnPropertyChanged(nameof(EstVide));
            OnPropertyChanged(nameof(AErreur));
            OnPropertyChanged(nameof(ADonnees));
            OnPropertyChanged(nameof(MessageVide));
            ReessayerCommand.NotifyCanExecuteChanged();
        }
    }

    public bool EstChargement => _etat == EtatSection.Chargement;
    public bool EstVide => _etat == EtatSection.Vide;
    public bool AErreur => _etat == EtatSection.Erreur;
    public bool ADonnees => _etat == EtatSection.Donnees;
    public string MessageVide => _messageVide();

    public string? MessageErreur
    {
        get => _messageErreurCourant;
        private set => SetProperty(ref _messageErreurCourant, value);
    }

    public IAsyncRelayCommand ReessayerCommand { get; }

    /// <summary>Vrai tant que le chargement n'a jamais été demandé (onglets à chargement paresseux).</summary>
    public bool JamaisChargee => !_dejaDemandee;

    /// <summary>Charge la section la première fois seulement (onglet ouvert pour la première fois) ; les appels suivants ne font rien.</summary>
    public Task AssurerChargementAsync() => _dejaDemandee ? Task.CompletedTask : ChargerAsync();

    /// <summary>(Re)charge la section. Si un chargement plus récent a démarré entre-temps (changement de période, « Réessayer »), le résultat obsolète est ignoré.</summary>
    public async Task ChargerAsync()
    {
        _dejaDemandee = true;
        var generation = Interlocked.Increment(ref _generation);
        Etat = EtatSection.Chargement;
        MessageErreur = null;

        try
        {
            var resultat = await _chargeur(CancellationToken.None);
            if (generation != Volatile.Read(ref _generation))
            {
                return;
            }

            Donnees = resultat;
            Etat = _estVide(resultat) ? EtatSection.Vide : EtatSection.Donnees;
        }
        catch (Exception)
        {
            // Jamais le texte de l'exception : seul le message propre à la section est montré (aucun message technique à l'utilisateur).
            if (generation != Volatile.Read(ref _generation))
            {
                return;
            }

            Donnees = null;
            MessageErreur = _messageErreur();
            Etat = EtatSection.Erreur;
        }
    }

    /// <summary>Remplace les données sans passer par la lecture (calcul dérivé d'autres sections).</summary>
    public void Definir(T donnees)
    {
        _dejaDemandee = true;
        Interlocked.Increment(ref _generation);
        Donnees = donnees;
        MessageErreur = null;
        Etat = _estVide(donnees) ? EtatSection.Vide : EtatSection.Donnees;
    }

    /// <summary>Passe la section en erreur sans lecture (une dépendance a échoué).</summary>
    public void Echouer()
    {
        _dejaDemandee = true;
        Interlocked.Increment(ref _generation);
        Donnees = null;
        MessageErreur = _messageErreur();
        Etat = EtatSection.Erreur;
    }

    /// <summary>Force une relecture au prochain « AssurerChargementAsync » (la période a changé alors que l'onglet n'est pas affiché).</summary>
    public void Invalider() => _dejaDemandee = false;
}
