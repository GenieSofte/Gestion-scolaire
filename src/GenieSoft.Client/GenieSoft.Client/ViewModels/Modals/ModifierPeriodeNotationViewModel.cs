using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Modifier une période de notation" (refonte Paramètres,
/// 2026-09-21) — édite Nom, date de début et date de fin via
/// PUT /api/periodes-notation/{id}.</summary>
public sealed partial class ModifierPeriodeNotationViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _periodeNotationId;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFin { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierPeriodeNotationViewModel(PeriodeNotationApiDto periode, IPeriodeNotationRepository servicePeriodesNotation)
    {
        _periodeNotationId = periode.Id;
        _servicePeriodesNotation = servicePeriodesNotation;

        Nom = periode.Nom;
        DateDebut = periode.DateDebut;
        DateFin = periode.DateFin;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire."
            : DateFin <= DateDebut ? "La date de fin doit être postérieure à la date de début."
            : null;
        if (NomErreur is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _servicePeriodesNotation.ModifierPeriodeNotationAsync(_periodeNotationId,
                new ModifierPeriodeNotationApiRequest(Nom, DateDebut!.Value.UtcDateTime, DateFin!.Value.UtcDateTime), CancellationToken.None);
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
