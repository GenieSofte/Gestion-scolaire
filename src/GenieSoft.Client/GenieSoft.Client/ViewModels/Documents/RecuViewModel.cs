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
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

using GenieSoft.Client.ViewModels.Modals;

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
/// Point 14.5 (2026-10-23, RAPPORT.md §124) : la page du reçu est maintenant
/// un <see cref="DocumentRecu"/> construit par <see cref="ConstructeurDocumentRecu"/>
/// — le logo, le nom, l'adresse et le signataire de l'établissement viennent de
/// son identité (Paramètres › Identité), plus aucun littéral écrit en dur — et
/// le même document s'exporte en PDF ou en Word et s'imprime, par le moteur du
/// bulletin. Le "versement X sur Y, échéance …" de la maquette d'origine reste
/// retiré : aucun concept de numéro de versement n'existe côté serveur
/// (Echeancier ne suit qu'un MontantPaye/Solde cumulés) — l'inventer serait
/// mentir à l'écran.
/// </summary>
public sealed partial class RecuViewModel : ViewModelBase, IDemandeNavigation, ISuiviExportBulletins
{
    private readonly IRecuRepository _serviceRecus;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IPaiementRepository _servicePaiements;
    private readonly IModePaiementRepository _serviceModesPaiement;
    private readonly IEcheancierRepository _serviceEcheanciers;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly ITypeFraisRepository? _serviceTypesFrais;
    private readonly IPeriodeFraisRepository? _servicePeriodesFrais;
    private readonly Guid? _recuId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter), nameof(PeutAnnulerRecu))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter), nameof(PeutAnnulerRecu))]
    public partial string? ErreurChargement { get; set; }

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    /// <summary>Écran d'où le reçu a été ouvert (Documents, Finances, fiche élève) ; null = liste des élèves.</summary>
    private readonly OrigineNavigation? _origine;

    public string LibelleRetour => _origine?.LibelleRetour ?? "Retour à la liste des élèves";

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
    public partial string MotifAffiche { get; set; } = ConstructeurDocumentRecu.MotifParDefaut;

    [ObservableProperty]
    public partial string MontantAffiche { get; set; } = "—";

    [ObservableProperty]
    public partial string SoldeRestantAffiche { get; set; } = "—";

    /// <summary>La page du reçu, telle qu'elle s'affiche, s'exporte et s'imprime ; null tant que le reçu n'est pas chargé.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherDocument), nameof(PeutExporter), nameof(PeutAnnulerRecu))]
    public partial DocumentRecu? Document { get; set; }

    public bool AfficherDocument => !EstChargement && ErreurChargement is null && Document is not null;

    // =====================================================================================================
    // Exporter et imprimer (RAPPORT.md §124) : même mécanisme que l'écran Bulletin (§117, §122)
    // =====================================================================================================

    /// <summary>Un export (PDF, Word ou impression) est en cours : les boutons attendent et l'avancement s'affiche.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutExporter), nameof(PeutAnnulerRecu))]
    public partial bool EstExportEnCours { get; set; }

    [ObservableProperty]
    public partial string? AvancementExport { get; set; }

    [ObservableProperty]
    public partial string? MessageErreurExport { get; set; }

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    public bool PeutExporter => AfficherDocument && !EstExportEnCours;

    /// <summary>Travail 16 : « Annuler ce reçu », pour un reçu affiché, encore valable, avec le droit recu.annuler.</summary>
    public bool PeutAnnulerRecu => PeutExporter && Document is { Annule: false } && GardeDroits.Autorise(CodesPermission.RecuAnnuler);

    [RelayCommand]
    private async Task AnnulerRecuAsync()
    {
        if (!PeutAnnulerRecu || _recuId is not { } recuId || Document is not { } document) return;
        var modale = new AnnulerRecuViewModel(document.NumeroRecu, document.Montant, SessionUtilisateur.NomComplet ?? "votre compte",
            (motDePasse, motif, ct) => _serviceRecus.AnnulerRecuAsync(recuId, motif, motDePasse, ct));
        if (await ServiceModal.Instance.OuvrirAsync(modale) is not { } avis) return;
        await ChargerAsync();
        MessageErreurExport = null;
        MessageConfirmation = $"Reçu {document.NumeroRecu} annulé (avis {avis}). Le reste à payer de l'élève a été mis à jour.";
    }

    /// <summary>« Exporter » et « Imprimer » : le reçu affiché, tel quel ; null s'il n'est pas (encore) affiché.</summary>
    public ExportRecu? PreparerExport(FormatExportBulletin format)
    {
        if (!PeutExporter || Document is not { } document) return null;

        MessageConfirmation = null;
        MessageErreurExport = null;
        return ExportDocuments.PourRecu(format, document);
    }

    public void SignalerAvancement(string? avancement)
    {
        AvancementExport = avancement;
        EstExportEnCours = avancement is not null;
    }

    public void ConfirmerExport(string message)
    {
        MessageErreurExport = null;
        MessageConfirmation = message;
        if (_recuId is { } id) _ = ImpressionsRecu.NoterAsync(id);
    }

    public void SignalerEchecExport(string message)
    {
        MessageConfirmation = null;
        MessageErreurExport = message;
    }

    [RelayCommand]
    private void FermerMessage()
    {
        MessageConfirmation = null;
        MessageErreurExport = null;
    }

    public RecuViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IRecuRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IPaiementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IModePaiementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEcheancierRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
               ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
               ConteneurApplication.Fournisseur.GetService<ITypeFraisRepository>(),
               ConteneurApplication.Fournisseur.GetService<IPeriodeFraisRepository>())
    {
    }

    public RecuViewModel(
        IRecuRepository serviceRecus, IEleveRepository serviceEleves, IClasseRepository serviceClasses,
        IInscriptionRepository serviceInscriptions, IPaiementRepository servicePaiements,
        IModePaiementRepository serviceModesPaiement, IEcheancierRepository serviceEcheanciers,
        IEtablissementRepository serviceEtablissement, IAnneeScolaireRepository serviceAnneesScolaires,
        ITypeFraisRepository? serviceTypesFrais = null, IPeriodeFraisRepository? servicePeriodesFrais = null)
    {
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceRecus = serviceRecus;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceInscriptions = serviceInscriptions;
        _servicePaiements = servicePaiements;
        _serviceModesPaiement = serviceModesPaiement;
        _serviceEcheanciers = serviceEcheanciers;
        _serviceEtablissement = serviceEtablissement;
        _serviceAnneesScolaires = serviceAnneesScolaires;

        _recuId = ContexteRecu.Prochain;
        ContexteRecu.Prochain = null;
        _origine = ContexteRecu.Origine;
        ContexteRecu.Origine = null;
        FilAriane = [new(_origine?.Libelle ?? "Élèves", false), new("Reçu", true)];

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
            var tacheEtablissement = _serviceEtablissement.ObtenirEtablissementAsync(ct);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(ct);
            await Task.WhenAll(
                tacheRecus, tacheEleves, tacheClasses, tacheInscriptions, tachePaiements, tacheModesPaiement, tacheEcheanciers,
                tacheEtablissement, tacheAnnees);

            var recu = tacheRecus.Result.FirstOrDefault(r => r.Id == _recuId.Value);
            if (recu is null)
            {
                ErreurChargement = "Ce reçu est introuvable.";
                return;
            }

            var eleve = tacheEleves.Result.FirstOrDefault(e => e.Id == recu.EleveId);
            var annees = tacheAnnees.Result;

            // L'année du reçu : celle qui contient sa date d'émission ; à défaut, celle de l'inscription de l'élève.
            var inscriptionsEleve = tacheInscriptions.Result.Where(i => i.EleveId == recu.EleveId).ToList();
            var annee = annees.FirstOrDefault(a => a.DateDebut.Date <= recu.DateEmission.Date && recu.DateEmission.Date <= a.DateFin.Date);
            var inscription = (annee is not null ? inscriptionsEleve.FirstOrDefault(i => i.AnneeScolaireId == annee.Id) : null)
                              ?? inscriptionsEleve.FirstOrDefault();
            annee ??= inscription is not null ? annees.FirstOrDefault(a => a.Id == inscription.AnneeScolaireId) : null;
            var classe = inscription is not null ? tacheClasses.Result.FirstOrDefault(c => c.Id == inscription.ClasseId) : null;
            var paiement = recu.PaiementId is { } paiementId ? tachePaiements.Result.FirstOrDefault(p => p.Id == paiementId) : null;
            var modePaiement = paiement is not null ? tacheModesPaiement.Result.FirstOrDefault(m => m.Id == paiement.ModePaiementId) : null;
            var soldeRestant = tacheEcheanciers.Result.Where(e => e.EleveId == recu.EleveId).Sum(e => e.Solde);

            // Travail 16 : une ligne par frais réglé par ce reçu (toutes ses lignes de paiement).
            var typesFrais = _serviceTypesFrais is null ? [] : await _serviceTypesFrais.ObtenirTypesFraisAsync(ct);
            var periodesFrais = _servicePeriodesFrais is null ? [] : await _servicePeriodesFrais.ObtenirPeriodesFraisAsync(ct);
            var lignes = tachePaiements.Result
                .Where(p => p.RecuId == recu.Id || p.Id == recu.PaiementId)
                .GroupBy(p => p.EcheancierId)
                .Select(g =>
                {
                    var echeancier = tacheEcheanciers.Result.FirstOrDefault(e => e.Id == g.Key);
                    var type = echeancier is null ? null : typesFrais.FirstOrDefault(t => t.Id == echeancier.TypeFraisId)?.Nom;
                    var periode = echeancier is null ? null : periodesFrais.FirstOrDefault(pf => pf.Id == echeancier.PeriodeFraisId)?.Libelle;
                    var designation = type is null ? (recu.Motif ?? ConstructeurDocumentRecu.MotifParDefaut)
                        : periode is null ? type : $"{type} — {periode}";
                    return new LigneEntreeRecu(designation, echeancier?.NetDu ?? 0m, g.Sum(p => p.Montant), echeancier?.Solde ?? 0m);
                })
                .ToList();
            // Plusieurs lignes ou une seule : le total imprimé est toujours celui du reçu ; s'il ne correspond pas, on garde l'ancienne présentation.
            if (lignes.Sum(l => l.Paye) != recu.Montant) lignes = [];

            var document = ConstructeurDocumentRecu.Construire(
                new EntreeDocumentRecu(recu, eleve, classe, modePaiement, soldeRestant, annee, tacheEtablissement.Result, lignes));
            // Finances 5d : dès la 2e sortie, la page dit qu'elle est un duplicata (le parent ne peut pas présenter deux originaux).
            var dejaSortis = await ImpressionsRecu.CompterAsync(recu.Id);
            if (dejaSortis > 0) document = document with { Titre = $"{document.Titre} — DUPLICATA n° {dejaSortis}" };

            NomEleveAffiche = document.Identite.NomEleve;
            MatriculeAffiche = document.Identite.Matricule;
            ClasseAffichee = document.Identite.Classe;
            ModePaiementAffiche = document.Identite.ModePaiement;
            NumeroRecuAffiche = recu.NumeroRecu;
            DateEmissionAffichee = recu.DateEmission.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("fr-FR"));
            MotifAffiche = document.Motif;
            MontantAffiche = document.Montant;
            SoldeRestantAffiche = document.SoldeRestant;
            EyebrowAffiche = recu.Annule ? "Reçu annulé" : $"Reçu émis le {DateEmissionAffichee}";
            Document = document;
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

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Ramène à l'écran d'où le reçu a été ouvert (avant le 2026-10-27 : toujours la liste des élèves, même depuis
    /// Finances ou Documents).</summary>
    [RelayCommand]
    private void Retour()
    {
        _origine?.PreparerRetour?.Invoke();
        NavigationDemandee?.Invoke(this, _origine?.Route ?? "eleves");
    }
}

/// <summary>Finances 5d : chaque export ou impression d'un reçu est noté au journal ; le compte donne le numéro de duplicata.
/// Sans base locale (tests), le compte vaut 0 et rien n'est noté : imprimer ne doit jamais échouer pour ça.</summary>
public static class ImpressionsRecu
{
    public static async Task<int> CompterAsync(Guid recuId)
    {
        try
        {
            await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            return await contexte.JournauxAudit.AsNoTracking().CountAsync(j => j.Action == ActionsAudit.ImpressionRecu && j.EntiteId == recuId);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    public static async Task NoterAsync(Guid recuId)
    {
        try
        {
            await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ImpressionRecu, "Recu", recuId, null, null, ModulesAudit.Frais);
            await contexte.SaveChangesAsync();
        }
        catch (Exception)
        {
            // Le reçu est déjà sorti : une trace manquante ne doit pas l'empêcher.
        }
    }
}
