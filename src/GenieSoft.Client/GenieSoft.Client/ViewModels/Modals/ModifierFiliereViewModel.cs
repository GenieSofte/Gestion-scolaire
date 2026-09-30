using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Renommer une filière" (refonte Paramètres, 2026-09-21) —
/// le type de filière n'est pas modifiable (voir Filiere.Modifier côté
/// Domain), seul le nom l'est, via PUT /api/filieres/{id}.</summary>
public sealed partial class ModifierFiliereViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _filiereId;
    private readonly IFiliereRepository _serviceFilieres;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierFiliereViewModel(FiliereApiDto filiere, IFiliereRepository serviceFilieres)
    {
        _filiereId = filiere.Id;
        _serviceFilieres = serviceFilieres;

        Nom = filiere.Nom;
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
            await _serviceFilieres.ModifierFiliereAsync(_filiereId, new ModifierFiliereApiRequest(Nom), CancellationToken.None);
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
