using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente TableauDeBordView. Dix sections sont branchées sur des données réelles :
/// établissement/année scolaire active (GET /api/etablissement + /api/annees-scolaires),
/// Élèves inscrits + delta (GET /api/eleves + /api/inscriptions), présence du jour et
/// absences en attente (GET /api/presences), répartition des paiements (GET
/// /api/syntheses-financieres), bulletins générés (GET /api/bulletins +
/// /api/periodes-notation), évolution des inscriptions (GET /api/inscriptions) et
/// activité récente (GET /api/journal-audit). Un seul chiffre reste structurellement
/// incomplet était "Paiements en retard" : le statut EnRetard de la synthèse serveur n'est jamais produit. Depuis le 2026-11-19
/// (RAPPORT.md §156), il est calculé sur les échéanciers de l'année active avec la règle de Finances (StatutFinancierEleve).
/// Le graphique d'évolution des inscriptions est une approximation
/// assumée : cumul du nombre d'enregistrements Inscription (tous statuts confondus)
/// par semaine, pas un décompte d'élèves actifs distincts à chaque instant T.
///
/// Audit équipe pluridisciplinaire (RAPPORT.md) : l'eyebrow "Complexe Scolaire Le
/// Sahel · Année 2026–2027" était un littéral XAML sans rapport avec l'établissement
/// réellement connecté — désormais résolu ci-dessous. "Nouvel élève"/"Voir la
/// liste"/"Traiter"/"Continuer" étaient des boutons sans Command — désormais de
/// vraies navigations (<see cref="IDemandeNavigation"/>) vers des écrans qui,
/// contrairement à l'époque où ces boutons avaient été laissés inertes, existent
/// tous aujourd'hui. Chaque section a aussi désormais un catch NON filtré (plus de
/// liste fermée de types d'exception, qui laissait fuiter silencieusement tout type
/// imprévu hors de ChargerAsync, jamais awaité) + <see cref="ErreurChargement"/>
/// (premier échec rencontré, message humain via TraducteurErreurs).
/// </summary>
public partial class TableauDeBordViewModel : ViewModelBase, IDemandeNavigation
{
    // Blocs selon les droits (RAPPORT.md §148) : le Comptable ne voit que l'argent et les effectifs, jamais l'appel ni les bulletins.
    public bool VoitPresences { get; } = GardeDroits.Autorise(CodesPermission.PresenceConsulter);
    public bool VoitBulletins { get; } = GardeDroits.AutoriseUnDe("bulletin.consulter", CodesPermission.NoteConsulter);
    public bool VoitFinances { get; } = GardeDroits.AutoriseUnDe(CodesPermission.PaiementConsulter, CodesPermission.EcheancierConsulter);

    private readonly IEleveRepository _serviceEleves;
    private readonly ISyntheseFinanciereRepository _serviceSynthesesFinancieres;
    private readonly IEcheancierRepository? _serviceEcheanciers;
    private readonly IPresenceRepository _servicePresences;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;
    private readonly IBulletinRepository _serviceBulletins;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IJournalAuditRepository _serviceJournalAudit;
    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;
    private readonly IClasseRepository? _serviceClasses;
    private int? _effectifInscrits;
    private HashSet<Guid>? _elevesComptes;

    /// <summary>Délai (jours) au-delà duquel une absence/un retard non
    /// justifié doit apparaître en "attention requise" — chargé depuis
    /// l'établissement (EtablissementApiDto.DelaiJustificationAbsenceJours,
    /// Paramètres &gt; Académique) ; 5 jours en repli tant qu'il n'a pas
    /// chargé, même valeur que l'ancien littéral figé.</summary>
    private int _delaiJustificationJours = 5;

    /// <summary>Raccourci « Nouvel élève » : <c>eleve.creer</c> (2026-10-28).</summary>
    public bool PeutCreerEleve { get; } = GardeDroits.Autorise(CodesPermission.EleveCreer);

    [ObservableProperty]
    public partial string Salutation { get; set; } = "Bonjour";

    /// <summary>Eyebrow du PageHeader — "{Établissement} · Année {libellé}",
    /// jusqu'ici un littéral XAML figé ("Complexe Scolaire Le Sahel · Année
    /// 2026–2027") sans aucun rapport avec l'établissement réellement
    /// connecté. "…" pendant le chargement, jamais l'ancien texte figé en
    /// repli.</summary>
    [ObservableProperty]
    public partial string EtablissementEtAnneeAffiche { get; set; } = "…";

    /// <summary>Premier message d'erreur humain rencontré pendant
    /// ChargerAsync (TraducteurErreurs.VersMessageHumain), ou null si tout a
    /// chargé — affiché en bandeau, sans jamais bloquer les sections qui ont
    /// réussi. Posée une seule fois (le PREMIER échec) : plusieurs sections
    /// en échec simultané ont presque toujours la même cause racine (réseau
    /// coupé), inutile d'empiler N fois le même message.</summary>
    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    /// <summary>"Sur les N derniers jours" (section "Attention requise") —
    /// N venait d'un littéral "5" partagé par ce texte ET par la fenêtre de
    /// calcul de ChargerPresencesAsync ; les deux lisent désormais
    /// _delaiJustificationJours (EtablissementApiDto.DelaiJustificationAbsenceJours,
    /// Paramètres &gt; Académique).</summary>
    [ObservableProperty]
    public partial string TexteFenetreJustification { get; set; } = "Sur les 5 derniers jours";

    [ObservableProperty]
    public partial string TexteElevesInscrits { get; set; } = "…";

    [ObservableProperty]
    public partial string DeltaElevesInscrits { get; set; } = "…";

    [ObservableProperty]
    public partial string TextePresenceAujourdhui { get; set; } = "…";

    [ObservableProperty]
    public partial string DeltaPresenceAujourdhui { get; set; } = "…";

    [ObservableProperty]
    public partial int NombreAbsencesEnAttente { get; set; }

    [ObservableProperty]
    public partial string TexteBulletinsGeneres { get; set; } = "…";

    [ObservableProperty]
    public partial string LibellePeriodeBulletins { get; set; } = "Aucune période active";

    [ObservableProperty]
    public partial string TexteMontantEnRetard { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<SegmentDonut> Segments { get; set; } = [];

    [ObservableProperty]
    public partial string TexteCentreDonut { get; set; } = "…";

    [ObservableProperty]
    public partial string LibelleCentreDonut { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int NombreAJour { get; set; }

    [ObservableProperty]
    public partial int NombrePartiel { get; set; }

    [ObservableProperty]
    public partial int NombreEnRetard { get; set; }

    [ObservableProperty]
    public partial int NombreSolde { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<Point> Points { get; set; } =
    [
        new(0, 130), new(104, 112.4), new(208, 91.3), new(312, 68.2), new(416, 32.2), new(520, 20),
    ];

    [ObservableProperty]
    public partial string EtiquetteDebutCourbe { get; set; } = "…";

    [ObservableProperty]
    public partial string ResumeCourbeInscriptions { get; set; } = "…";

    public ObservableCollection<ActiviteRecenteLigne> ActivitesRecentes { get; } = [];

    [ObservableProperty]
    public partial bool ActiviteRecenteVide { get; set; }

    /// <summary>Vrai tant que ChargerAsync n'a pas fini ses 5 sections — utile aux tests
    /// (attendre la fin réelle du chargement plutôt qu'une propriété intermédiaire).</summary>
    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    public TableauDeBordViewModel() : this(
        ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<ISyntheseFinanciereRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IPresenceRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IPeriodeNotationRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IBulletinRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IJournalAuditRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
        ConteneurApplication.Fournisseur.GetService<IEcheancierRepository>(),
        ConteneurApplication.Fournisseur.GetService<IClasseRepository>())
    {
    }

    public TableauDeBordViewModel(
        IEleveRepository serviceEleves,
        ISyntheseFinanciereRepository serviceSynthesesFinancieres,
        IPresenceRepository servicePresences,
        IPeriodeNotationRepository servicePeriodesNotation,
        IBulletinRepository serviceBulletins,
        IInscriptionRepository serviceInscriptions,
        IJournalAuditRepository serviceJournalAudit,
        IEtablissementRepository serviceEtablissement,
        IAnneeScolaireRepository serviceAnneesScolaires,
        IEcheancierRepository? serviceEcheanciers = null,
        IClasseRepository? serviceClasses = null)
    {
        _serviceClasses = serviceClasses;
        _serviceEcheanciers = serviceEcheanciers;
        _serviceEleves = serviceEleves;
        _serviceSynthesesFinancieres = serviceSynthesesFinancieres;
        _servicePresences = servicePresences;
        _servicePeriodesNotation = servicePeriodesNotation;
        _serviceBulletins = serviceBulletins;
        _serviceInscriptions = serviceInscriptions;
        _serviceJournalAudit = serviceJournalAudit;
        _serviceEtablissement = serviceEtablissement;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _ = ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        try
        {
            Salutation = SessionUtilisateur.NomComplet is { Length: > 0 } nomComplet
                ? $"Bonjour, {nomComplet.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? nomComplet}"
                : "Bonjour";

            if (!SessionUtilisateur.EstConnecte)
            {
                TexteElevesInscrits = "—";
                TexteCentreDonut = "—";
                return;
            }

            await ChargerEtablissementAsync();

            IReadOnlyList<EleveApiDto>? eleves = null;

            try
            {
                eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
                _effectifInscrits = await CompterInscritsAsync(eleves);
                TexteElevesInscrits = _effectifInscrits.Value.ToString("N0", CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                TexteElevesInscrits = "—";
                ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
            }

            await ChargerSynthesesFinancieresAsync();
            await ChargerInscriptionsAsync();
            if (VoitPresences) await ChargerPresencesAsync();
            await ChargerBulletinsAsync();
            await ChargerActiviteRecenteAsync();
        }
        finally
        {
            EstChargement = false;
        }
    }

    /// <summary>Établissement + année scolaire active pour l'eyebrow du
    /// PageHeader, et délai de justification des absences (partagé avec
    /// ChargerPresencesAsync) — même sélection d'année "active" que
    /// MatieresFicheViewModel.ObtenirAnneeActiveAsync (bornes
    /// DateDebut/DateFin, repli sur la plus récente).</summary>
    private async Task ChargerEtablissementAsync()
    {
        try
        {
            var tacheEtablissement = _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            await Task.WhenAll(tacheEtablissement, tacheAnnees);

            var aujourdHui = DateTime.Today;
            var anneeActive = ReglesEffectif.AnneeEnCours(tacheAnnees.Result, aujourdHui);

            EtablissementEtAnneeAffiche = anneeActive is null
                ? tacheEtablissement.Result.Nom
                : $"{tacheEtablissement.Result.Nom} · Année {anneeActive.Libelle}";

            _delaiJustificationJours = tacheEtablissement.Result.DelaiJustificationAbsenceJours;
            TexteFenetreJustification = $"Sur les {_delaiJustificationJours} derniers jours";
        }
        catch (Exception ex)
        {
            EtablissementEtAnneeAffiche = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>Un statut par élève, calculé comme dans Finances (mêmes échéanciers de l'année active, même StatutFinancierEleve) : le
    /// tableau de bord et Finances ne peuvent plus donner deux nombres d'élèves en retard différents. « En retard » regroupe ici
    /// En retard et Impayé, comme la carte « élève(s) en retard » de Finances.</summary>
    private async Task<IReadOnlyList<SyntheseFinanciereApiDto>> CalculerSynthesesAsync(IEcheancierRepository serviceEcheanciers)
    {
        var tacheEcheanciers = serviceEcheanciers.ObtenirEcheanciersAsync(CancellationToken.None);
        var tacheAnnees = _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
        await Task.WhenAll(tacheEcheanciers, tacheAnnees);

        var aujourdHui = DateTime.Today;
        var anneeActive = ReglesEffectif.AnneeEnCours(tacheAnnees.Result, aujourdHui);
        var echeanciers = anneeActive is null
            ? tacheEcheanciers.Result
            : tacheEcheanciers.Result.Where(e => e.AnneeScolaireId is null || e.AnneeScolaireId == anneeActive.Id);

        return echeanciers.GroupBy(e => e.EleveId).Select(g =>
        {
            var totalDu = g.Sum(e => e.MontantTotal) - g.Sum(e => e.MontantReduction);
            var totalPaye = g.Sum(e => e.MontantPaye);
            var solde = Math.Max(0m, totalDu - totalPaye);
            var prochaine = g.Where(e => e.Solde > 0 && e.Echeance.HasValue).OrderBy(e => e.Echeance).FirstOrDefault()?.Echeance;
            var statut = Finances.StatutFinancierEleve.Calculer(solde, totalPaye, prochaine, DateTime.Today) switch
            {
                Finances.StatutPaiementCalcule.AJour when solde <= 0 => StatutPaiementEleveApi.Solde,
                Finances.StatutPaiementCalcule.AJour when totalPaye > 0 => StatutPaiementEleveApi.Partiel,
                Finances.StatutPaiementCalcule.AJour => StatutPaiementEleveApi.AJour,
                _ => StatutPaiementEleveApi.EnRetard,
            };
            return new SyntheseFinanciereApiDto(g.Key, g.Key, totalDu, totalPaye, solde, statut);
        }).ToList();
    }

    private async Task ChargerSynthesesFinancieresAsync()
    {
        try
        {
            var syntheses = _serviceEcheanciers is null
                ? await _serviceSynthesesFinancieres.ObtenirSynthesesFinancieresAsync(CancellationToken.None)
                : await CalculerSynthesesAsync(_serviceEcheanciers);

            NombreAJour = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.AJour);
            NombrePartiel = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.Partiel);
            NombreEnRetard = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.EnRetard);
            NombreSolde = syntheses.Count(s => s.StatutPaiement == StatutPaiementEleveApi.Solde);

            var montantEnRetard = syntheses.Where(s => s.StatutPaiement == StatutPaiementEleveApi.EnRetard).Sum(s => s.SoldeRestant);
            TexteMontantEnRetard = NombreEnRetard == 0
                ? "Aucun paiement en retard"
                : $"{montantEnRetard.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ")} FCFA en attente";

            var total = syntheses.Count;
            Segments = total == 0
                ? []
                :
                [
                    new SegmentDonut(NombreAJour * 100d / total, Pinceau("SuccessBrush")),
                    new SegmentDonut(NombrePartiel * 100d / total, Pinceau("InfoBrush")),
                    new SegmentDonut(NombreEnRetard * 100d / total, Pinceau("WarnBrush")),
                    new SegmentDonut(NombreSolde * 100d / total, Pinceau("Sage600Brush")),
                ];

            TexteCentreDonut = total == 0 ? "—" : $"{NombreAJour * 100d / total:0} %";
            LibelleCentreDonut = "à jour";
        }
        catch (Exception ex)
        {
            TexteCentreDonut = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>Même règle que Statistiques et Classes (ReglesEffectif) : élèves actifs inscrits cette année, pas tous les élèves
    /// jamais créés. Sans le service des classes (anciens tests), les classes supprimées ne peuvent pas être écartées.</summary>
    private async Task<int> CompterInscritsAsync(IReadOnlyList<EleveApiDto> eleves)
    {
        var annee = ReglesEffectif.AnneeEnCours(await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None), DateTime.Today);
        if (annee is null) { _elevesComptes = []; return 0; }
        var inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
        var classes = _serviceClasses is null
            ? inscriptions.Select(i => i.ClasseId).Distinct().Select(id => new ClasseApiDto(id, "", Guid.Empty, null, annee.Id, null, default, default, null)).ToList()
            : await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
        _elevesComptes = ReglesEffectif.Inscrits(eleves, classes, inscriptions, annee.Id).Select(l => l.Eleve.Id).ToHashSet();
        return _elevesComptes.Count;
    }

    private async Task ChargerInscriptionsAsync()
    {
        try
        {
            var inscriptions = await _serviceInscriptions.ObtenirInscriptionsAsync(CancellationToken.None);
            var dates = inscriptions.Where(i => i.DateCreation is not null).Select(i => i.DateCreation!.Value.Date).ToList();

            if (dates.Count == 0)
            {
                DeltaElevesInscrits = "Historique d'inscriptions indisponible";
                EtiquetteDebutCourbe = "—";
                ResumeCourbeInscriptions = "Historique d'inscriptions indisponible";
                return;
            }

            var aujourdHui = DateTime.UtcNow.Date;

            var nouvellesCetteSemaine = dates.Count(d => d >= aujourdHui.AddDays(-7));
            DeltaElevesInscrits = nouvellesCetteSemaine == 0
                ? "Aucune nouvelle inscription cette semaine"
                : $"+{nouvellesCetteSemaine} cette semaine";

            double[] abscisses = [0, 104, 208, 312, 416, 520];
            var bornes = Enumerable.Range(0, 6).Select(i => aujourdHui.AddDays(-35 + i * 7)).ToArray();
            var cumuls = bornes.Select(borne => dates.Count(d => d <= borne)).ToArray();

            const double yHaut = 20, yBas = 130;
            var min = cumuls.Min();
            var max = cumuls.Max();
            Points = Enumerable.Range(0, 6)
                .Select(i => new Point(abscisses[i], max == min ? (yHaut + yBas) / 2 : yBas - (cumuls[i] - min) * (yBas - yHaut) / (max - min)))
                .ToList();

            EtiquetteDebutCourbe = bornes[0].ToString("d MMMM", CultureInfo.GetCultureInfo("fr-FR"));
            var delta = cumuls[^1] - cumuls[0];
            ResumeCourbeInscriptions =
                $"{cumuls[0].ToString("N0", CultureInfo.InvariantCulture)} → {cumuls[^1].ToString("N0", CultureInfo.InvariantCulture)} inscriptions depuis le {EtiquetteDebutCourbe} · {(delta >= 0 ? "+" : string.Empty)}{delta.ToString("N0", CultureInfo.InvariantCulture)}";
        }
        catch (Exception ex)
        {
            DeltaElevesInscrits = "—";
            ResumeCourbeInscriptions = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    private async Task ChargerPresencesAsync()
    {
        try
        {
            var presences = await _servicePresences.ObtenirPresencesAsync(CancellationToken.None);
            var aujourdHui = DateTime.UtcNow.Date;
            var presencesAujourdHui = presences.Where(p => p.Date.Date == aujourdHui).ToList();

            if (presencesAujourdHui.Count == 0)
            {
                TextePresenceAujourdhui = "—";
                DeltaPresenceAujourdhui = "Aucun appel enregistré aujourd'hui";
            }
            else
            {
                var presents = presencesAujourdHui.Count(p => p.Statut == StatutPresenceApi.Present);
                var taux = presents * 100.0 / presencesAujourdHui.Count;
                TextePresenceAujourdhui = $"{taux.ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',')} %";
                DeltaPresenceAujourdhui = $"{presents.ToString("N0", CultureInfo.InvariantCulture)} sur {presencesAujourdHui.Count.ToString("N0", CultureInfo.InvariantCulture)} élèves";
            }

            var fenetreJustification = aujourdHui.AddDays(-_delaiJustificationJours);
            NombreAbsencesEnAttente = presences.Count(p =>
                p.Date.Date >= fenetreJustification &&
                p.Statut != StatutPresenceApi.Present &&
                (p.JustificationStatut is null || p.JustificationStatut == StatutJustificationApi.EnAttente));
        }
        catch (Exception ex)
        {
            TextePresenceAujourdhui = "—";
            DeltaPresenceAujourdhui = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    private async Task ChargerBulletinsAsync()
    {
        try
        {
            var periodes = await _servicePeriodesNotation.ObtenirPeriodesNotationAsync(CancellationToken.None);
            var periodeActive = periodes.FirstOrDefault(p => p.EnCours);

            if (periodeActive is null)
            {
                LibellePeriodeBulletins = "Aucune période active";
                TexteBulletinsGeneres = "—";
                return;
            }

            LibellePeriodeBulletins = periodeActive.Nom;

            var bulletins = await _serviceBulletins.ObtenirBulletinsAsync(null, periodeActive.Id, null, CancellationToken.None);
            // Numérateur et dénominateur avec la même règle (ReglesEffectif) : jamais « 105 / 100 ».
            if (_elevesComptes is null)
            {
                TexteBulletinsGeneres = "—"; // effectif illisible : pas de fraction fausse
                return;
            }

            var elevesActifs = _elevesComptes.Count;
            var elevesAvecBulletin = bulletins.Select(b => b.EleveId).Distinct().Count(_elevesComptes.Contains);

            TexteBulletinsGeneres = elevesActifs == 0
                ? elevesAvecBulletin.ToString("N0", CultureInfo.InvariantCulture)
                : $"{elevesAvecBulletin.ToString("N0", CultureInfo.InvariantCulture)} / {elevesActifs.ToString("N0", CultureInfo.InvariantCulture)}";
        }
        catch (Exception ex)
        {
            LibellePeriodeBulletins = "—";
            TexteBulletinsGeneres = "—";
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    private async Task ChargerActiviteRecenteAsync()
    {
        try
        {
            ActivitesRecentes.Clear();

            // RAPPORT.md §102 : le journal dit qui a fait quoi — il n'est lisible que par qui détient « journal_audit.consulter » (l'encart l'exposait à tous).
            // Sans ce droit, l'encart reste vide, sans message d'erreur : ce n'est pas une panne.
            if (!GardeDroits.Autorise(CodesPermission.JournalAuditConsulter))
            {
                ActiviteRecenteVide = true;
                return;
            }

            // Quatre entrées suffisent : on ne lit que celles-là, pas tout le journal (qui grossit sans fin).
            var page = await _serviceJournalAudit.ObtenirPageAsync(new FiltreJournal(), 1, 4, CancellationToken.None);
            var aujourdHui = DateTime.Today;

            foreach (var entree in page.Entrees)
            {
                var local = entree.Horodatage.ToLocalTime();
                var heure = local.Date == aujourdHui ? local.ToString("HH:mm") : local.ToString("dd/MM HH:mm");
                // Libellés lisibles, partagés avec la page Journal d'audit : plus de « modification · frais ».
                var sousTitre = entree.Module is { Length: > 0 } module ? $"{entree.NomUtilisateur} · {JournalAudit.LibellesAudit.Module(module)}" : entree.NomUtilisateur;
                ActivitesRecentes.Add(new ActiviteRecenteLigne(heure, JournalAudit.LibellesAudit.Action(entree.Action).Libelle, sousTitre));
            }

            ActiviteRecenteVide = ActivitesRecentes.Count == 0;
        }
        catch (Exception ex)
        {
            ActivitesRecentes.Clear();
            ActiviteRecenteVide = true;
            ErreurChargement ??= TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    /// <summary>Même mécanisme de résolution que le converter RessourceEnPinceau
    /// (Converters/RessourceConverters.cs) et que PrimitivesGraphiquesDemoViewModel :
    /// SegmentDonut.Couleur veut un IBrush déjà résolu, pas une clé de ressource
    /// à résoudre plus tard dans le gabarit.</summary>
    private static IBrush Pinceau(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is IBrush pinceau
            ? pinceau
            : Brushes.Transparent;

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Bouton "Nouvel élève" du PageHeader — jusqu'ici sans Command
    /// (audit équipe pluridisciplinaire, RAPPORT.md) ; ElevesNouveauView
    /// existe et est déjà routée ("eleves-nouveau", voir MainViewModel).</summary>
    [RelayCommand]
    private void VoirNouvelEleve() => NavigationDemandee?.Invoke(this, "eleves-nouveau");

    /// <summary>"Voir la liste" — carte "Attention requise" des paiements en retard.</summary>
    [RelayCommand]
    private void VoirPaiementsEnRetard() => NavigationDemandee?.Invoke(this, "finances");

    /// <summary>"Traiter" — carte "Attention requise" des absences en attente de justification.</summary>
    [RelayCommand]
    private void TraiterAbsences() => NavigationDemandee?.Invoke(this, "presences");

    /// <summary>"Continuer" — carte "Attention requise" de la génération des bulletins.</summary>
    [RelayCommand]
    private void ContinuerBulletins() => NavigationDemandee?.Invoke(this, "notes");
}

/// <summary>Une ligne d'"Activité récente" du Tableau de bord, projetée depuis JournalAuditEntreeApiDto.</summary>
public sealed record ActiviteRecenteLigne(string Heure, string Titre, string SousTitre);
