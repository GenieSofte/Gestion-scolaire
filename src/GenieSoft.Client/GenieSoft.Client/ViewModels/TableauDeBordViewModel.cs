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
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente TableauDeBordView. Neuf sections sont branchées sur des données réelles :
/// Élèves inscrits + delta (GET /api/eleves + /api/inscriptions), présence du jour et
/// absences en attente (GET /api/presences), répartition des paiements (GET
/// /api/syntheses-financieres), bulletins générés (GET /api/bulletins +
/// /api/periodes-notation), évolution des inscriptions (GET /api/inscriptions) et
/// activité récente (GET /api/journal-audit). Un seul chiffre reste structurellement
/// incomplet : "Paiements en retard" (NombreEnRetard/MontantEnRetard) — le calcul
/// backend (SyntheseFinanciereCalculateur) ne compare jamais Echeancier.Echeance à
/// aujourd'hui, donc StatutPaiementEleve.EnRetard n'est encore jamais produit ; ce
/// chiffre affichera 0 tant que ça reste vrai côté Sidikou (demande transmise,
/// RAPPORT.md §35). Le graphique d'évolution des inscriptions est une approximation
/// assumée : cumul du nombre d'enregistrements Inscription (tous statuts confondus)
/// par semaine, pas un décompte d'élèves actifs distincts à chaque instant T.
/// </summary>
public partial class TableauDeBordViewModel : ViewModelBase
{
    private readonly IEleveRepository _serviceEleves;
    private readonly ISyntheseFinanciereRepository _serviceSynthesesFinancieres;
    private readonly IPresenceRepository _servicePresences;
    private readonly IPeriodeNotationRepository _servicePeriodesNotation;
    private readonly IBulletinRepository _serviceBulletins;
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IJournalAuditRepository _serviceJournalAudit;

    [ObservableProperty]
    public partial string Salutation { get; set; } = "Bonjour";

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
        ConteneurApplication.Fournisseur.GetRequiredService<IJournalAuditRepository>())
    {
    }

    public TableauDeBordViewModel(
        IEleveRepository serviceEleves,
        ISyntheseFinanciereRepository serviceSynthesesFinancieres,
        IPresenceRepository servicePresences,
        IPeriodeNotationRepository servicePeriodesNotation,
        IBulletinRepository serviceBulletins,
        IInscriptionRepository serviceInscriptions,
        IJournalAuditRepository serviceJournalAudit)
    {
        _serviceEleves = serviceEleves;
        _serviceSynthesesFinancieres = serviceSynthesesFinancieres;
        _servicePresences = servicePresences;
        _servicePeriodesNotation = servicePeriodesNotation;
        _serviceBulletins = serviceBulletins;
        _serviceInscriptions = serviceInscriptions;
        _serviceJournalAudit = serviceJournalAudit;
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

            IReadOnlyList<EleveApiDto>? eleves = null;

            try
            {
                eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
                TexteElevesInscrits = eleves.Count.ToString("N0", CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
            {
                TexteElevesInscrits = "—";
            }

            await ChargerSynthesesFinancieresAsync();
            await ChargerInscriptionsAsync();
            await ChargerPresencesAsync();
            await ChargerBulletinsAsync(eleves);
            await ChargerActiviteRecenteAsync();
        }
        finally
        {
            EstChargement = false;
        }
    }

    private async Task ChargerSynthesesFinancieresAsync()
    {
        try
        {
            var syntheses = await _serviceSynthesesFinancieres.ObtenirSynthesesFinancieresAsync(CancellationToken.None);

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
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            TexteCentreDonut = "—";
        }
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
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            DeltaElevesInscrits = "—";
            ResumeCourbeInscriptions = "—";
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

            var fenetreJustification = aujourdHui.AddDays(-5);
            NombreAbsencesEnAttente = presences.Count(p =>
                p.Date.Date >= fenetreJustification &&
                p.Statut != StatutPresenceApi.Present &&
                (p.JustificationStatut is null || p.JustificationStatut == StatutJustificationApi.EnAttente));
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            TextePresenceAujourdhui = "—";
            DeltaPresenceAujourdhui = "—";
        }
    }

    private async Task ChargerBulletinsAsync(IReadOnlyList<EleveApiDto>? eleves)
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
            var elevesActifs = eleves?.Count(e => e.Actif) ?? 0;
            var elevesAvecBulletin = bulletins.Select(b => b.EleveId).Distinct().Count();

            TexteBulletinsGeneres = elevesActifs == 0
                ? elevesAvecBulletin.ToString("N0", CultureInfo.InvariantCulture)
                : $"{elevesAvecBulletin.ToString("N0", CultureInfo.InvariantCulture)} / {elevesActifs.ToString("N0", CultureInfo.InvariantCulture)}";
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            LibellePeriodeBulletins = "—";
            TexteBulletinsGeneres = "—";
        }
    }

    private async Task ChargerActiviteRecenteAsync()
    {
        try
        {
            var entrees = await _serviceJournalAudit.ObtenirJournalAuditAsync(CancellationToken.None);
            var aujourdHui = DateTime.UtcNow.Date;

            ActivitesRecentes.Clear();
            foreach (var entree in entrees.Take(4))
            {
                var local = entree.Horodatage.ToLocalTime();
                var heure = local.Date == aujourdHui ? local.ToString("HH:mm") : local.ToString("dd/MM HH:mm");
                var sousTitre = entree.Module is { Length: > 0 } module ? $"{entree.NomUtilisateur} · {module}" : entree.NomUtilisateur;
                ActivitesRecentes.Add(new ActiviteRecenteLigne(heure, entree.Action, sousTitre));
            }

            ActiviteRecenteVide = ActivitesRecentes.Count == 0;
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ActivitesRecentes.Clear();
            ActiviteRecenteVide = true;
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
}

/// <summary>Une ligne d'"Activité récente" du Tableau de bord, projetée depuis JournalAuditEntreeApiDto.</summary>
public sealed record ActiviteRecenteLigne(string Heure, string Titre, string SousTitre);
