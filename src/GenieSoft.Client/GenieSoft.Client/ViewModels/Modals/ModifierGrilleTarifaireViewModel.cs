using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier le montant d'une grille tarifaire" (refonte
/// Paramètres, 2026-09-21) — la combinaison secteur × type d'enseignement ×
/// type de frais × période n'est pas modifiable (voir
/// GrilleTarifaire.Modifier côté Domain), seul le montant l'est, via
/// PUT /api/grilles-tarifaires/{id}.</summary>
public sealed partial class ModifierGrilleTarifaireViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _grilleTarifaireId;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;

    public string Nom { get; }

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? MontantErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierGrilleTarifaireViewModel(GrilleTarifaireLigne grille, IGrilleTarifaireRepository serviceGrillesTarifaires)
    {
        _grilleTarifaireId = grille.Id;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;

        Nom = grille.Nom;
        Montant = grille.Montant;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        MontantErreur = Montant is null or <= 0 ? "Le montant doit être strictement positif." : null;
        if (MontantErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceGrillesTarifaires.ModifierGrilleTarifaireAsync(_grilleTarifaireId, new ModifierGrilleTarifaireApiRequest(Montant!.Value), CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
            // Même raison que ParametresFraisViewModel.AjouterGrilleTarifaireAsync
            // (2026-10-01) : ServiceGrillesTarifairesLocal.
            // ModifierGrilleTarifaireAsync lève DomainException ("Grille
            // tarifaire introuvable.") si la grille a disparu entre
            // l'ouverture de cette modale et l'enregistrement — ce catch
            // manquait.
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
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
