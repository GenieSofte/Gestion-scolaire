using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente RecuView : le reçu de paiement réel d'un élève — réécriture
/// complète du 2026-09-20 (recommandation UX/UI validée), remplaçant le
/// reçu figé d'"Aminata Souleymane" affiché quel que soit le contexte.
///
/// L'identité vient de ContexteRecu.Prochain (posé par
/// FinancesViewModel.VoirRecu, "Voir le reçu" du menu d'une ligne) ; toutes
/// les données affichées viennent de GET /api/recus croisé avec Élèves/
/// Classes/Inscriptions/Paiements/Modes de paiement/Échéanciers déjà
/// établis comme patron dans ce chantier (voir BulletinViewModel).
///
/// "Imprimer" est retiré : aucune capacité PDF/impression réelle n'existe
/// dans ce projet (même raisonnement qu'ailleurs). Le "versement X sur Y,
/// échéance …" de la maquette d'origine est retiré : aucun concept de
/// numéro de versement n'existe côté serveur (Echeancier ne suit qu'un
/// MontantPaye/Solde cumulés) — l'inventer serait mentir à l'écran.
/// </summary>
public sealed partial class RecuViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IRecuRepository _serviceRecus;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IPaiementRepository _servicePaiements;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly Guid? _recuId;

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Reçu", true),
    ];

    [ObservableProperty]
    public partial string EyebrowAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NomEleveAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MatriculeAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ClasseAffichee { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ModePaiementAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string NumeroRecuAffiche { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DateEmissionAffichee { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MotifAffiche { get; set; } = "Frais de scolarité";

    [ObservableProperty]
    public partial string MontantAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string SoldeRestantAffiche { get; set; } = "—";

    public RecuViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IRecuRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPaiementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IModePaiementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>())
    {
    }

    public RecuViewModel(
        IRecuRepository serviceRecus, IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IInscriptionRepository serviceInscriptions, IPaiementRepository servicePaiements,
        IModePaiementRepository serviceModesPaiement, IEcheancierRepository serviceEcheanciers)
    {
        _serviceRecus = serviceRecus;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _servicePaiements = servicePaiements;
        _serviceModesPaiement = serviceModesPaiement;
        _serviceEcheanciers = serviceEcheanciers;

        _recuId = ContexteRecu.Prochain;
        ContexteRecu.Prochain = null;

        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (_recuId is null || !SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Aucun reçu sélectionné — ouvrez cet écran depuis « Voir le reçu » sur une ligne de Finances.";
            EstChargement = false;
            return;
        }

        try
        {
            var ct = CancellationToken.None;
            var tacheRecus = _serviceRecus.ObtenirRecusAsync(ct);
            var tacheEleves = _serviceEleves.ObtenirElevesAsync(ct);
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheInscriptions = _serviceInscriptions.ObtenirInscriptionsAsync(ct);
            var tachePaiements = _servicePaiements.ObtenirPaiementsAsync(ct);
            var tacheModesPaiement = _serviceModesPaiement.ObtenirModesPaiementAsync(ct);
            var tacheEcheanciers = _serviceEcheanciers.ObtenirEcheanciersAsync(ct);
            await Task.WhenAll(tacheRecus, tacheEleves, tacheClasses, tacheInscriptions, tachePaiements, tacheModesPaiement, tacheEcheanciers);

            var recu = tacheRecus.Result.FirstOrDefault(r => r.Id == _recuId.Value);
            if (recu is null)
            {
                ErreurChargement = "Ce reçu est introuvable.";
                return;
            }

            var eleve = tacheEleves.Result.FirstOrDefault(e => e.Id == recu.EleveId);
            var inscription = tacheInscriptions.Result.FirstOrDefault(i => i.EleveId == recu.EleveId);
            var classe = inscription is not null ? tacheClasses.Result.FirstOrDefault(c => c.Id == inscription.ClasseId) : null;
            var paiement = recu.PaiementId is { } paiementId ? tachePaiements.Result.FirstOrDefault(p => p.Id == paiementId) : null;
            var modePaiement = paiement is not null ? tacheModesPaiement.Result.FirstOrDefault(m => m.Id == paiement.ModePaiementId) : null;
            var soldeRestant = tacheEcheanciers.Result.Where(e => e.EleveId == recu.EleveId).Sum(e => e.Solde);

            NomEleveAffiche = eleve is not null ? $"{eleve.Prenom} {eleve.Nom}" : "—";
            MatriculeAffiche = eleve?.NumeroMatricule ?? "—";
            ClasseAffichee = classe?.Nom ?? "—";
            ModePaiementAffiche = modePaiement?.Libelle ?? "—";
            NumeroRecuAffiche = recu.NumeroRecu;
            DateEmissionAffichee = recu.DateEmission.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"));
            MotifAffiche = string.IsNullOrWhiteSpace(recu.Motif) ? "Frais de scolarité" : recu.Motif;
            MontantAffiche = $"{FormaterFcfa(recu.Montant)} FCFA";
            SoldeRestantAffiche = $"{FormaterFcfa(soldeRestant)} FCFA";
            EyebrowAffiche = recu.Annule ? "Reçu annulé" : $"Reçu émis le {DateEmissionAffichee}";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "eleves");
}
