using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Renommer un niveau scolaire" (refonte Paramètres,
/// 2026-09-21) — le cycle n'est pas modifiable (voir
/// NiveauClasse.Modifier côté Domain), seul le nom l'est,
/// via PUT /api/niveaux-classes/{id}.</summary>
public sealed partial class ModifierNiveauClasseViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _niveauClasseId;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierNiveauClasseViewModel(NiveauClasseApiDto niveau, INiveauClasseRepository serviceNiveauxClasses)
    {
        _niveauClasseId = niveau.Id;
        _serviceNiveauxClasses = serviceNiveauxClasses;

        Nom = niveau.Nom;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        if (NomErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceNiveauxClasses.ModifierNiveauClasseAsync(_niveauClasseId, new ModifierNiveauClasseApiRequest(Nom), CancellationToken.None);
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
