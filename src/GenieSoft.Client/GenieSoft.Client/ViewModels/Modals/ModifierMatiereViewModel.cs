using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier une matière" (2026-09-20, même gabarit que
/// ModifierEnseignantView) : édite les seuls champs réellement mutables
/// d'une matière (Nom, Code, via PUT /api/matieres/{id}). Le Coefficient et
/// les Cycles de la maquette d'origine ne sont PAS ici — voir le commentaire
/// de tête de MatiereLigne : ce ne sont plus des champs uniques mais des
/// résumés dérivés de coefficients par niveau, gérés dans leur propre carte
/// de la fiche (MatieresFicheViewModel), pas dans ce formulaire d'identité.
/// </summary>
public sealed partial class ModifierMatiereViewModel : ModalViewModelBase<bool>
{
    private readonly MatiereLigne _matiere;
    private readonly IMatiereRepository _serviceMatieres;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial string Code { get; set; }

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierMatiereViewModel(MatiereLigne matiere, IMatiereRepository serviceMatieres)
    {
        _matiere = matiere;
        _serviceMatieres = serviceMatieres;

        Nom = matiere.Nom;
        Code = matiere.Code ?? string.Empty;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la matière est obligatoire." : null;
        CodeErreur = string.IsNullOrWhiteSpace(Code) ? "Le code est obligatoire." : null;

        if (NomErreur is not null || CodeErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceMatieres.ModifierMatiereAsync(_matiere.Id, new ModifierMatiereApiRequest(Nom, Code), CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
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
