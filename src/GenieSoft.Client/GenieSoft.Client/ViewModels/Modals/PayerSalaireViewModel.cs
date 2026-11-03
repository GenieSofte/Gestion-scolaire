using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Payer le salaire » (spec 2026-11-03) : enseignant et mois fixés par la ligne de l'onglet Salaires. Montant proposé
/// (reste du mois, ou taux × heures), toujours modifiable. Un mois déjà entièrement payé demande une confirmation EN LIGNE, jamais une
/// deuxième modale (ServiceModal n'en autorise qu'une à la fois, voir EnregistrerDepenseViewModel.DemandeConfirmationArchiverCategorie).</summary>
public sealed partial class PayerSalaireViewModel : ModalViewModelBase<bool>
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    private readonly LigneSalaire _ligne;
    private readonly DateTime _mois;
    private readonly ISalairesRepository _salaires;

    public string Titre { get; }

    public bool EstHoraire { get; }

    /// <summary>« Déjà payé ce mois : 100 000 FCFA », ou vide si rien n'a encore été payé.</summary>
    public string? DejaPayeAffiche { get; }

    public string? PrevuAffiche { get; }

    public ObservableCollection<ModePaiementApiDto> ModesDisponibles { get; }

    [ObservableProperty]
    public partial ModePaiementApiDto? ModeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurMode { get; set; }

    [ObservableProperty]
    public partial decimal? NombreHeures { get; set; }

    partial void OnNombreHeuresChanged(decimal? value) => Montant = CalculSalaires.MontantPropose(_ligne.Remuneration, _ligne.Paye, value);

    [ObservableProperty]
    public partial string? ErreurHeures { get; set; }

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DatePaiement { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial string? ErreurDate { get; set; }

    [ObservableProperty]
    public partial string? Reference { get; set; }

    [ObservableProperty]
    public partial string? Description { get; set; }

    [ObservableProperty]
    public partial bool DemandeConfirmationDoublePaiement { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerDoublePaiementCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public PayerSalaireViewModel(LigneSalaire ligne, DateTime mois, IReadOnlyList<ModePaiementApiDto> modesPaiement, ISalairesRepository salaires)
    {
        _ligne = ligne;
        _mois = CalculSalaires.Mois(mois);
        _salaires = salaires;

        Titre = $"Payer le salaire — {ligne.Nom}, {_mois.ToString("MMMM yyyy", Fr)}";
        EstHoraire = ligne.Remuneration?.Mode == ModeRemuneration.Horaire;
        DejaPayeAffiche = ligne.Paye > 0 ? $"Déjà payé ce mois : {SalaireLigne.Fcfa(ligne.Paye)}" : null;
        PrevuAffiche = ligne.Remuneration is null ? "Aucun salaire prévu pour cet enseignant." : null;
        ModesDisponibles = new ObservableCollection<ModePaiementApiDto>(modesPaiement.Where(m => !m.EstArchive));
        ModeSelectionne = ModesDisponibles.FirstOrDefault();
        Montant = CalculSalaires.MontantPropose(ligne.Remuneration, ligne.Paye, null);
    }

    private bool PeutEnregistrer => !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        ErreurMode = ModeSelectionne is null ? "Sélectionnez un mode de paiement." : null;
        ErreurMontant = Montant is null or <= 0
            ? "Le montant doit être strictement positif."
            : Montant > 9_999_999_999.99m ? "Le montant ne peut pas dépasser 9 999 999 999,99." : null;
        ErreurHeures = NombreHeures is { } h && (h < 0 || h > Depense.NombreHeuresMax)
            ? $"Le nombre d'heures doit être compris entre 0 et {Depense.NombreHeuresMax:0}."
            : null;
        ErreurDate = DatePaiement is null
            ? "La date du paiement est obligatoire."
            : DatePaiement.Value.Date > DateTimeOffset.Now.Date.AddDays(1) ? "La date du paiement ne peut pas être dans le futur." : null;
        if (ErreurMode is not null || ErreurMontant is not null || ErreurHeures is not null || ErreurDate is not null) return;

        if ((_ligne.Etat is EtatSalaire.Paye or EtatSalaire.TropPaye) && _ligne.Remuneration?.Mode == ModeRemuneration.Mensuel)
        {
            DemandeConfirmationDoublePaiement = true;
            return;
        }

        await PayerAsync();
    }

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task ConfirmerDoublePaiementAsync()
    {
        DemandeConfirmationDoublePaiement = false;
        await PayerAsync();
    }

    [RelayCommand]
    private void AnnulerDoublePaiement() => DemandeConfirmationDoublePaiement = false;

    private async Task PayerAsync()
    {
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _salaires.PayerSalaireAsync(
                new PayerSalaireApiRequest(
                    _ligne.EnseignantId, _mois, ModeSelectionne!.Id, decimal.Round(Montant!.Value, 2), DatePaiement!.Value.DateTime,
                    EstHoraire ? NombreHeures : null,
                    string.IsNullOrWhiteSpace(Reference) ? null : Reference.Trim(),
                    string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()),
                CancellationToken.None);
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
