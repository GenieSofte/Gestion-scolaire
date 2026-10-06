using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la dynamisation du 2026-09-30 (RAPPORT.md §35) : Présence du jour,
/// absences en attente de justification, bulletins générés, évolution des
/// inscriptions et activité récente étaient jusque-là entièrement codés en
/// dur (aucune donnée n'existe pour "Paiements en retard" tant que
/// SyntheseFinanciereCalculateur ne compare pas Echeancier.Echeance à
/// aujourd'hui côté Sidikou — ce chiffre reste hors périmètre ici).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class TableauDeBordViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdEleveActif = Guid.NewGuid();
    private static readonly Guid IdEleveInactif = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdPeriodeEnCours = Guid.NewGuid();

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([
                new EleveApiDto(IdEleveActif, "NE-0001", "Aïcha", "Boubacar", Guid.NewGuid(), true),
                new EleveApiDto(IdEleveInactif, "NE-0002", "Moussa", "Adamou", Guid.NewGuid(), false),
            ]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeSyntheseFinanciereRepository : ISyntheseFinanciereRepository
    {
        public List<SyntheseFinanciereApiDto> Syntheses { get; set; } = [];
        public Task<IReadOnlyList<SyntheseFinanciereApiDto>> ObtenirSynthesesFinancieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<SyntheseFinanciereApiDto>>(Syntheses);
    }

    private sealed class FakePresenceRepository : IPresenceRepository
    {
        public List<PresenceApiDto> Presences { get; set; } = [];
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PresenceApiDto>>(Presences);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeNotationRepository : IPeriodeNotationRepository
    {
        public List<PeriodeNotationApiDto> Periodes { get; set; } = [];
        public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>(Periodes);
        public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeBulletinRepository : IBulletinRepository
    {
        public List<BulletinApiDto> Bulletins { get; set; } = [];
        public Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<BulletinApiDto>>(Bulletins.Where(b => periodeId is null || b.PeriodeId == periodeId).ToList());
        public Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct) => throw new NotSupportedException();
        public Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public List<InscriptionApiDto> Inscriptions { get; set; } = [];
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>(Inscriptions);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeJournalAuditRepository : IJournalAuditRepository
    {
        public List<JournalAuditEntreeApiDto> Entrees { get; set; } = [];
        public Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<JournalAuditEntreeApiDto>>(Entrees);
    }

    private static InscriptionApiDto Inscription(DateTime dateCreation) =>
        new(Guid.NewGuid(), IdEleveActif, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive, dateCreation);

    private static async Task<(TableauDeBordViewModel Vm, FakeSyntheseFinanciereRepository Finances, FakePresenceRepository Presences,
        FakePeriodeNotationRepository Periodes, FakeBulletinRepository Bulletins, FakeInscriptionRepository Inscriptions, FakeJournalAuditRepository Journal)>
        CreerViewModelPretAsync(string nomComplet = "Halima Issoufou")
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, nomComplet, []);

        var finances = new FakeSyntheseFinanciereRepository();
        var presences = new FakePresenceRepository();
        var periodes = new FakePeriodeNotationRepository();
        var bulletins = new FakeBulletinRepository();
        var inscriptions = new FakeInscriptionRepository();
        var journal = new FakeJournalAuditRepository();

        var vm = new TableauDeBordViewModel(new FakeEleveRepository(), finances, presences, periodes, bulletins, inscriptions, journal);

        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

        return (vm, finances, presences, periodes, bulletins, inscriptions, journal);
    }

    [Fact]
    public async Task Salutation_utilise_le_prenom_reel_de_la_session()
    {
        try
        {
            var (vm, _, _, _, _, _, _) = await CreerViewModelPretAsync("Halima Issoufou");
            Assert.Equal("Bonjour, Halima", vm.Salutation);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Presence_du_jour_est_calculee_depuis_les_presences_reelles_du_jour_uniquement()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var presences = new FakePresenceRepository
            {
                Presences =
                [
                    new PresenceApiDto(Guid.NewGuid(), IdEleveActif, IdClasse, DateTime.UtcNow.Date, StatutPresenceApi.Present, null, null, null),
                    new PresenceApiDto(Guid.NewGuid(), IdEleveActif, IdClasse, DateTime.UtcNow.Date, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
                    // Hors fenêtre (hier) : ne doit pas compter dans le taux du jour.
                    new PresenceApiDto(Guid.NewGuid(), IdEleveActif, IdClasse, DateTime.UtcNow.Date.AddDays(-1), StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
                ],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), presences,
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), new FakeJournalAuditRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("50,0 %", vm.TextePresenceAujourdhui);
            Assert.Equal("1 sur 2 élèves", vm.DeltaPresenceAujourdhui);
            // Les 2 absences en attente (jour + veille) sont dans la fenêtre de justification de 5 jours.
            Assert.Equal(2, vm.NombreAbsencesEnAttente);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Bulletins_generes_compte_les_eleves_distincts_avec_bulletin_sur_la_periode_en_cours()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var periodes = new FakePeriodeNotationRepository
            {
                Periodes = [new PeriodeNotationApiDto(IdPeriodeEnCours, IdAnnee, "T1", DateTime.Today.AddMonths(-1), DateTime.Today.AddMonths(2), false, true)],
            };
            var bulletins = new FakeBulletinRepository
            {
                Bulletins =
                [
                    new BulletinApiDto(Guid.NewGuid(), Guid.NewGuid(), IdPeriodeEnCours, IdEleveActif, IdClasse, 1, StatutBulletinApi.Genere, [], null),
                ],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                periodes, bulletins, new FakeInscriptionRepository(), new FakeJournalAuditRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("T1", vm.LibellePeriodeBulletins);
            // 1 élève actif (IdEleveActif) avec bulletin sur 1 élève actif au total (IdEleveInactif exclu).
            Assert.Equal("1 / 1", vm.TexteBulletinsGeneres);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Sans_periode_en_cours_les_bulletins_affichent_un_etat_honnete_plutot_que_zero_fictif()
    {
        try
        {
            var (vm, _, _, _, _, _, _) = await CreerViewModelPretAsync();
            Assert.Equal("Aucune période active", vm.LibellePeriodeBulletins);
            Assert.Equal("—", vm.TexteBulletinsGeneres);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Delta_inscriptions_compte_les_inscriptions_des_7_derniers_jours()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var inscriptions = new FakeInscriptionRepository
            {
                Inscriptions =
                [
                    Inscription(DateTime.UtcNow.AddDays(-2)),
                    Inscription(DateTime.UtcNow.AddDays(-3)),
                    Inscription(DateTime.UtcNow.AddDays(-40)), // hors fenêtre de la semaine
                ],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), inscriptions, new FakeJournalAuditRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("+2 cette semaine", vm.DeltaElevesInscrits);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Activite_recente_projette_les_4_dernieres_entrees_du_journal_audit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var journal = new FakeJournalAuditRepository
            {
                Entrees =
                [
                    new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow, "Halima Issoufou", "Paiement enregistré", "Finances", "Paiement"),
                    new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-5), "Moussa Adamou", "Note ajoutée", null, "Note"),
                ],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), journal);

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.False(vm.ActiviteRecenteVide);
            Assert.Equal(2, vm.ActivitesRecentes.Count);
            Assert.Equal("Paiement enregistré", vm.ActivitesRecentes[0].Titre);
            Assert.Equal("Halima Issoufou · Finances", vm.ActivitesRecentes[0].SousTitre);
            Assert.Equal("Moussa Adamou", vm.ActivitesRecentes[1].SousTitre);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Activite_recente_vide_affiche_l_etat_vide_plutot_que_des_exemples_fictifs()
    {
        try
        {
            var (vm, _, _, _, _, _, _) = await CreerViewModelPretAsync();
            Assert.True(vm.ActiviteRecenteVide);
            Assert.Empty(vm.ActivitesRecentes);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
