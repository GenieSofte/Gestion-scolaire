using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Renommer » d'un type de frais ou d'une période (RAPPORT.md §100, Phase 1). Une seule modale pour les deux : seuls le titre, le libellé du
/// champ et les deux actions (valider, enregistrer) changent, fournis par la section qui l'ouvre. Le texte du champ est contrôlé par la MÊME règle du
/// Domaine que la création, avant tout appel au service ; le service la rejoue au moment d'enregistrer.</summary>
public sealed partial class RenommerElementFraisViewModel : ModalViewModelBase<bool>
{
    private readonly Func<string, string?> _valider;
    private readonly Func<string, CancellationToken, Task> _enregistrer;
    private readonly string _messageEchec;

    public RenommerElementFraisViewModel(
        string titre, string libelleChamp, string valeurActuelle, string aide,
        Func<string, string?> valider, Func<string, CancellationToken, Task> enregistrer, string messageEchec)
    {
        Titre = titre;
        LibelleChamp = libelleChamp;
        Aide = aide;
        Valeur = valeurActuelle;
        _valider = valider;
        _enregistrer = enregistrer;
        _messageEchec = messageEchec;
    }

    public string Titre { get; }

    public string LibelleChamp { get; }

    public string Aide { get; }

    /// <summary>Le nom tel qu'il a été enregistré (nettoyé), pour le message de réussite. Renseigné seulement après un enregistrement réussi.</summary>
    public string ValeurEnregistree { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Valeur { get; set; }

    [ObservableProperty]
    public partial string? ValeurErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnValeurChanged(string value) => ValeurErreur = null;

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ValeurErreur = _valider(Valeur);
        if (ValeurErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var propre = TexteNormalise.Nettoyer(Valeur);
            await _enregistrer(propre, CancellationToken.None);
            ValeurEnregistree = propre;
            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception)
        {
            MessageErreur = _messageEchec;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
