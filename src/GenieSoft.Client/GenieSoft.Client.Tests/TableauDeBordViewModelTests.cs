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

        /// <summary>Appels de l'encart « Activité récente » (RAPPORT.md §102) : il ne lit plus tout le journal, seulement quelques entrées par page.</summary>
        public int AppelsPage { get; private set; }

        public Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct)
        {
            AppelsPage++;
            return Task.FromResult(new PageJournal(Entrees.Take(taillePage).ToList(), Entrees.Count, page, taillePage));
        }

        public Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto? Echec { get; set; }
        public EtablissementApiDto Etablissement { get; set; } = new(
            IdEtablissement, "École Test", SecteurApi.Prive, null, null, null, null,
            null, null, null, null, 10m, 5, 60, false, false);

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
            => LeveUneErreur ? throw new AppelApiEchoueException("Serveur indisponible.") : Task.FromResult(Etablissement);

        public bool LeveUneErreur { get; set; }

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Annees { get; set; } =
            [new(IdAnnee, "2026-2027", DateTime.UtcNow.AddMonths(-3), DateTime.UtcNow.AddMonths(9))];

        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Annees);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static InscriptionApiDto Inscription(DateTime dateCreation) =>
        new(Guid.NewGuid(), IdEleveActif, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive, dateCreation);

    private static async Task<(TableauDeBordViewModel Vm, FakeSyntheseFinanciereRepository Finances, FakePresenceRepository Presences,
        FakePeriodeNotationRepository Periodes, FakeBulletinRepository Bulletins, FakeInscriptionRepository Inscriptions,
        FakeJournalAuditRepository Journal, FakeEtablissementRepository Etablissement)>
        CreerViewModelPretAsync(string nomComplet = "Halima Issoufou")
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, nomComplet, []);

        var finances = new FakeSyntheseFinanciereRepository();
        var presences = new FakePresenceRepository();
        var periodes = new FakePeriodeNotationRepository();
        var bulletins = new FakeBulletinRepository();
        var inscriptions = new FakeInscriptionRepository();
        var journal = new FakeJournalAuditRepository();
        var etablissement = new FakeEtablissementRepository();

        var vm = new TableauDeBordViewModel(new FakeEleveRepository(), finances, presences, periodes, bulletins, inscriptions, journal,
            etablissement, new FakeAnneeScolaireRepository());

        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

        return (vm, finances, presences, periodes, bulletins, inscriptions, journal, etablissement);
    }

    private sealed class FakeEcheancierRepository(params EcheancierApiDto[] echeanciers) : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EcheancierApiDto>>(echeanciers);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>RAPPORT.md §156 : le tableau de bord comptait 0 élève en retard alors que Finances en montrait. Il applique maintenant la
    /// même règle (échéance dépassée et solde restant), sur les mêmes échéanciers.</summary>
    [Fact]
    public async Task Les_echeances_depassees_comptent_en_retard_comme_dans_Finances()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Halima Issoufou", []);
            EcheancierApiDto Ech(Guid eleve, decimal total, decimal paye, int jours) => new(Guid.NewGuid(), eleve, Guid.NewGuid(), Guid.NewGuid(), total,
                DateTime.Today.AddDays(jours), paye, total - paye, StatutEcheancierApi.Actif, AnneeScolaireId: IdAnnee);
            var echeanciers = new FakeEcheancierRepository(
                Ech(Guid.NewGuid(), 50_000, 10_000, -10), // partiel, échéance dépassée : en retard
                Ech(Guid.NewGuid(), 50_000, 0, -3),       // rien payé, dépassée : impayé, compté en retard
                Ech(Guid.NewGuid(), 50_000, 20_000, 15),  // partiel, pas encore dû
                Ech(Guid.NewGuid(), 50_000, 50_000, -30)); // soldé

            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), new FakeJournalAuditRepository(),
                new FakeEtablissementRepository(), new FakeAnneeScolaireRepository(), echeanciers);
            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal(2, vm.NombreEnRetard);
            Assert.Equal(1, vm.NombrePartiel);
            Assert.Equal(1, vm.NombreSolde);
            Assert.Contains("90 000", vm.TexteMontantEnRetard);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Salutation_utilise_le_prenom_reel_de_la_session()
    {
        try
        {
            var (vm, _, _, _, _, _, _, _) = await CreerViewModelPretAsync("Halima Issoufou");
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
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PresenceConsulter]);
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
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), new FakeJournalAuditRepository(), new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());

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
                periodes, bulletins, new FakeInscriptionRepository(), new FakeJournalAuditRepository(), new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("T1", vm.LibellePeriodeBulletins);
            // Numérateur et dénominateur suivent la même règle (ReglesEffectif) : aucune inscription ici, donc aucun élève compté,
            // et le bulletin d'un élève non inscrit n'est pas compté (sinon « 105 / 100 »).
            Assert.Equal("0", vm.TexteBulletinsGeneres);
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
            var (vm, _, _, _, _, _, _, _) = await CreerViewModelPretAsync();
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
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), inscriptions, new FakeJournalAuditRepository(), new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());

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
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.JournalAuditConsulter]);
            var journal = new FakeJournalAuditRepository
            {
                Entrees =
                [
                    new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow, "Halima Issoufou", "Paiement enregistré", "Finances", "Paiement"),
                    new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow.AddMinutes(-5), "Moussa Adamou", "Note ajoutée", null, "Note"),
                ],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), journal, new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());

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
    public async Task Activite_recente_affiche_des_libelles_lisibles_et_non_les_codes_du_journal()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.JournalAuditConsulter]);
            var journal = new FakeJournalAuditRepository
            {
                Entrees = [new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow, "Halima Issoufou", "changement_mot_de_passe", "utilisateur", "Utilisateur")],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), journal, new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Mot de passe changé", vm.ActivitesRecentes[0].Titre);
            Assert.Equal("Halima Issoufou · Utilisateurs", vm.ActivitesRecentes[0].SousTitre);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Activite_recente_reste_vide_sans_erreur_ni_lecture_pour_qui_n_a_pas_le_droit_de_consulter_le_journal()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var journal = new FakeJournalAuditRepository
            {
                Entrees = [new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow, "Halima Issoufou", "creation", "frais", "TypeFrais")],
            };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), journal, new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.True(vm.ActiviteRecenteVide);
            Assert.Empty(vm.ActivitesRecentes);
            Assert.Equal(0, journal.AppelsPage);
            Assert.Null(vm.ErreurChargement);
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
            var (vm, _, _, _, _, _, _, _) = await CreerViewModelPretAsync();
            Assert.True(vm.ActiviteRecenteVide);
            Assert.Empty(vm.ActivitesRecentes);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Audit équipe pluridisciplinaire (RAPPORT.md) : l'eyebrow du
    /// PageHeader était un littéral XAML ("Complexe Scolaire Le Sahel ·
    /// Année 2026–2027"), sans rapport avec l'établissement connecté.</summary>
    [Fact]
    public async Task EtablissementEtAnnee_reflete_letablissement_et_lannee_active_reels()
    {
        try
        {
            var (vm, _, _, _, _, _, _, _) = await CreerViewModelPretAsync();
            Assert.Equal("École Test · Année 2026-2027", vm.EtablissementEtAnneeAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Une_erreur_de_chargement_affiche_un_message_humain_plutot_que_rien()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var etablissement = new FakeEtablissementRepository { LeveUneErreur = true };
            var vm = new TableauDeBordViewModel(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
                new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), new FakeJournalAuditRepository(),
                etablissement, new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("—", vm.EtablissementEtAnneeAffiche);
            Assert.Equal("Serveur indisponible.", vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Aucune_erreur_de_chargement_quand_tout_a_reussi()
    {
        try
        {
            var (vm, _, _, _, _, _, _, _) = await CreerViewModelPretAsync();
            Assert.Null(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Theory]
    [InlineData("VoirNouvelEleve", "eleves-nouveau")]
    [InlineData("VoirPaiementsEnRetard", "finances")]
    [InlineData("TraiterAbsences", "presences")]
    [InlineData("ContinuerBulletins", "notes")]
    public async Task Les_boutons_dactions_naviguent_vers_le_bon_ecran(string nomCommande, string cleAttendue)
    {
        try
        {
            var (vm, _, _, _, _, _, _, _) = await CreerViewModelPretAsync();
            string? cible = null;
            vm.NavigationDemandee += (_, cle) => cible = cle;

            var commande = nomCommande switch
            {
                "VoirNouvelEleve" => vm.VoirNouvelEleveCommand,
                "VoirPaiementsEnRetard" => vm.VoirPaiementsEnRetardCommand,
                "TraiterAbsences" => vm.TraiterAbsencesCommand,
                "ContinuerBulletins" => vm.ContinuerBulletinsCommand,
                _ => throw new ArgumentOutOfRangeException(nameof(nomCommande)),
            };
            commande.Execute(null);

            Assert.Equal(cleAttendue, cible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void Le_raccourci_nouvel_eleve_n_est_propose_qu_avec_eleve_creer()
    {
        TableauDeBordViewModel Creer() => new(new FakeEleveRepository(), new FakeSyntheseFinanciereRepository(), new FakePresenceRepository(),
            new FakePeriodeNotationRepository(), new FakeBulletinRepository(), new FakeInscriptionRepository(), new FakeJournalAuditRepository(),
            new FakeEtablissementRepository(), new FakeAnneeScolaireRepository());
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            Assert.False(Creer().PeutCreerEleve);

            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.EleveCreer]);
            Assert.True(Creer().PeutCreerEleve);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
