using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Salaire prévu » de la fiche enseignant (spec 2026-11-03) : salaire du mois, ou prix d'une heure pour un vacataire.
/// Même gabarit et mêmes garde-fous qu'<see cref="AnnulerDepenseViewModel"/>.</summary>
public sealed partial class DefinirRemunerationViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _enseignantId;
    private readonly ISalairesRepository _salaires;

    public string Titre { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LibelleMontant))]
    public partial bool EstHoraire { get; set; }

    public string LibelleMontant => EstHoraire ? "Prix d'une heure (FCFA)" : "Salaire du mois (FCFA)";

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public DefinirRemunerationViewModel(Guid enseignantId, string nomEnseignant, RemunerationApiDto? actuelle, ISalairesRepository salaires)
    {
        _enseignantId = enseignantId;
        _salaires = salaires;
        Titre = $"Salaire prévu — {nomEnseignant}";
        EstHoraire = actuelle?.Mode == ModeRemuneration.Horaire;
        Montant = actuelle?.Montant;
    }

    private bool PeutEnregistrer => !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        ErreurMontant = Montant is null or <= 0
            ? "Le salaire doit être strictement positif."
            : Montant > 9_999_999_999.99m ? "Le salaire ne peut pas dépasser 9 999 999 999,99." : null;
        if (ErreurMontant is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _salaires.DefinirRemunerationAsync(
                _enseignantId, EstHoraire ? ModeRemuneration.Horaire : ModeRemuneration.Mensuel, decimal.Round(Montant!.Value, 2), CancellationToken.None);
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

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
