using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Lier un tuteur existant » (RAPPORT.md §106). Avant, « Ajouter » créait TOUJOURS un nouveau tuteur : un frère ou une sœur du même parent produisait un doublon.
/// Ici on retrouve un tuteur déjà enregistré dans l'établissement (par nom ou par numéro de téléphone) et on le lie à l'élève ; il n'est jamais lié deux fois au même élève.</summary>
public sealed partial class LierTuteurEleveViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _eleveId;
    private readonly string _nomEleve;
    private readonly IServiceFicheEleve _fiche;
    private readonly IEleveTuteurRepository _liens;

    public LierTuteurEleveViewModel(Guid eleveId, string nomEleve, IServiceFicheEleve fiche, IEleveTuteurRepository liens)
    {
        _eleveId = eleveId;
        _nomEleve = nomEleve;
        _fiche = fiche;
        _liens = liens;
        ChargementRecherche = RechercherAsync();
    }

    public string Titre => $"Lier un tuteur à {_nomEleve}";

    public string Consigne => "Choisissez un tuteur déjà enregistré dans l'établissement (un parent d'un frère ou d'une sœur, par exemple).";

    public ObservableCollection<TuteurLiable> Resultats { get; } = [];

    /// <summary>Recherche en cours ou dernière recherche terminée (observable par les tests).</summary>
    public Task ChargementRecherche { get; private set; }

    [ObservableProperty]
    public partial string Terme { get; set; } = string.Empty;

    [ObservableProperty]
    public partial TuteurLiable? Selection { get; set; }

    [ObservableProperty]
    public partial string? SelectionErreur { get; set; }

    [ObservableProperty]
    public partial bool ContactUrgence { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial string MessageResultats { get; set; } = string.Empty;

    public bool AUnMessageResultats => !string.IsNullOrEmpty(MessageResultats);

    /// <summary>Nom du tuteur lié, lu par l'appelant après une fermeture réussie pour composer le message de succès.</summary>
    public string? TuteurLie { get; private set; }

    partial void OnMessageResultatsChanged(string value) => OnPropertyChanged(nameof(AUnMessageResultats));

    partial void OnTermeChanged(string value) => ChargementRecherche = RechercherAsync();

    partial void OnSelectionChanged(TuteurLiable? value) => SelectionErreur = null;

    private async Task RechercherAsync()
    {
        var terme = Terme;
        try
        {
            var trouves = await _fiche.ObtenirTuteursLiablesAsync(_eleveId, terme, CancellationToken.None);
            if (terme != Terme)
            {
                return; // une frappe plus récente a relancé la recherche
            }

            Resultats.Clear();
            foreach (var t in trouves)
            {
                Resultats.Add(t);
            }

            MessageResultats = trouves.Count > 0
                ? string.Empty
                : string.IsNullOrWhiteSpace(terme)
                    ? "Aucun autre tuteur n'est enregistré dans l'établissement. Utilisez « Ajouter » pour en créer un."
                    : $"Aucun tuteur ne correspond à « {terme.Trim()} ».";
        }
        catch (Exception)
        {
            Resultats.Clear();
            MessageResultats = "La recherche n'a pas pu être faite. Réessayez.";
        }
    }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        if (Selection is not { } tuteur)
        {
            SelectionErreur = "Choisissez le tuteur à lier.";
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _liens.CreerEleveTuteurAsync(new CreerEleveTuteurApiRequest(_eleveId, tuteur.TuteurId, ContactUrgence, null), CancellationToken.None);
            TuteurLie = $"{tuteur.Prenom} {tuteur.Nom}";
            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            MessageErreur = $"Impossible de lier ce tuteur : {ex.Message}";
        }
        catch (Exception)
        {
            MessageErreur = "Le tuteur n'a pas pu être lié. Aucune modification n'a été enregistrée. Réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours)
        {
            Fermer(false);
        }
    }
}
