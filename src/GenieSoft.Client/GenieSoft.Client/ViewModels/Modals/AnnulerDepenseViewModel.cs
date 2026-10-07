using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Annuler une dépense" — motif obligatoire, jamais de suppression physique (traçabilité
/// comptable, même raisonnement que l'annulation d'un reçu). Audit équipe pluridisciplinaire
/// dédié à l'interface principale du module Finances (RAPPORT.md).
/// </summary>
public sealed partial class AnnulerDepenseViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _depenseId;
    private readonly IDepenseRepository _serviceDepenses;

    public string Recapitulatif { get; }

    [ObservableProperty]
    public partial string MotifAnnulation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurMotif { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public AnnulerDepenseViewModel(Guid depenseId, string recapitulatif, IDepenseRepository serviceDepenses)
    {
        _depenseId = depenseId;
        _serviceDepenses = serviceDepenses;
        Recapitulatif = recapitulatif;
    }

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
        ErreurMotif = string.IsNullOrWhiteSpace(MotifAnnulation)
            ? "Le motif d'annulation est obligatoire."
            : MotifAnnulation.Trim().Length > 250 ? "Le motif ne peut pas dépasser 250 caractères." : null;

        if (ErreurMotif is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceDepenses.AnnulerDepenseAsync(_depenseId, MotifAnnulation.Trim(), CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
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

    private bool PeutConfirmer => !EstEnCours;

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
