using System.Collections.Generic;
using System.Net.Http;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>
/// Couvre la dynamisation du 2026-09-30 (RAPPORT.md §36) : panneau établissement/dernière
/// synchronisation réels, et "Rester connecté sur ce poste" persiste réellement une session
/// au lieu d'être une case sans effet — voir ServiceSessionPersistante/ServiceAuthLocale
/// (IServiceRestaurationSessionLocale) pour la mécanique elle-même, testée séparément.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ConnexionViewModelTests
{
    /// <summary>Double de test minimal d'IServiceAuthentification — reproduit le même
    /// comportement observable que ServiceAuthentification/ServiceAuthLocale : ouvre
    /// réellement SessionUtilisateur en cas de succès (sans quoi la persistance de
    /// session, qui lit SessionUtilisateur.UtilisateurId après coup, ne serait pas
    /// testable fidèlement).</summary>
    private sealed class ServiceAuthentificationDeTest : IServiceAuthentification
    {
        private readonly Exception? _exceptionALever;
        private readonly bool _doitChangerMotDePasse;
        public int NombreAppels { get; private set; }
        public Guid UtilisateurIdOuverte { get; } = Guid.NewGuid();

        public ServiceAuthentificationDeTest(Exception? exceptionALever = null, bool doitChangerMotDePasse = false)
        {
            _exceptionALever = exceptionALever;
            _doitChangerMotDePasse = doitChangerMotDePasse;
        }

        public Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
        {
            NombreAppels++;
            if (_exceptionALever is not null) return Task.FromException(_exceptionALever);

            SessionUtilisateur.Ouvrir(jeton: null, UtilisateurIdOuverte, "Test", [], _doitChangerMotDePasse);
            return Task.CompletedTask;
        }
    }

    /// <summary>Connexion qui ne répond qu'au signal du test : simule un serveur hébergé qui se réveille.</summary>
    private sealed class ServiceAuthentificationLente : IServiceAuthentification
    {
        public TaskCompletionSource Reponse { get; } = new();

        public async Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
        {
            await Reponse.Task;
            SessionUtilisateur.Ouvrir(jeton: null, Guid.NewGuid(), "Test", []);
        }
    }

    private sealed class FakeServiceRestaurationSessionLocale : IServiceRestaurationSessionLocale
    {
        public ResultatRestaurationSession Resultat { get; set; } = ResultatRestaurationSession.SessionInvalide;
        public Guid? UtilisateurIdRecu { get; private set; }

        public Task<ResultatRestaurationSession> RestaurerAsync(Guid utilisateurId, CancellationToken ct)
        {
            UtilisateurIdRecu = utilisateurId;
            if (Resultat == ResultatRestaurationSession.SessionRestauree)
                SessionUtilisateur.Ouvrir(jeton: null, utilisateurId, "Restauré", []);

            return Task.FromResult(Resultat);
        }
    }

    private sealed class FakeServiceSessionPersistante : IServiceSessionPersistante
    {
        public Guid? UtilisateurIdPersiste { get; private set; }
        public int NombreEffacements { get; private set; }

        public Task EnregistrerAsync(Guid utilisateurId, CancellationToken ct)
        {
            UtilisateurIdPersiste = utilisateurId;
            return Task.CompletedTask;
        }

        public async Task<Guid?> LireAsync(CancellationToken ct)
        {
            // Force un vrai point de suspension (comme le ferait une lecture disque réelle) :
            // sans ça, la chaîne fire-and-forget de TenterRestaurerSessionAsync (déclenchée
            // depuis le constructeur de ConnexionViewModel) s'exécuterait entièrement de
            // façon synchrone avec des doubles déjà complétés, et pourrait lever
            // ConnexionReussie avant même que l'appelant ait eu l'occasion de s'y abonner.
            await Task.Yield();
            return UtilisateurIdPersiste;
        }

        public void Effacer()
        {
            UtilisateurIdPersiste = null;
            NombreEffacements++;
        }
    }

    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto? Etablissement { get; set; } = new(
            Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Public, "Niamey", "Niamey",
            null, null, null, null, null, null, 10m, 5, 45, false, true);

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) =>
            Etablissement is null
                ? Task.FromException<EtablissementApiDto>(new DomainException("Établissement introuvable en local — synchronisez d'abord."))
                : Task.FromResult(Etablissement);

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Annees { get; set; } = [];
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Annees);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeJournalSynchronisationRepository : IJournalSynchronisationRepository
    {
        public DateTime? DerniereSynchronisation { get; set; }
        public Task<DateTime?> ObtenirDerniereSynchronisationReussieAsync(CancellationToken ct) => Task.FromResult(DerniereSynchronisation);
    }

    /// <summary>Double de test minimal d'IServiceLicenceAppareil — soit renvoie un statut
    /// (chemin en ligne, voir EnregistrerContactEtObtenirStatutAsync), soit lève l'exception
    /// fournie (chemin hors ligne, voir VerifierLicenceAppareilAsync/ConnexionViewModel).</summary>
    private sealed class FakeServiceLicenceAppareil : IServiceLicenceAppareil
    {
        private readonly StatutLicenceApiDto? _statut;
        private readonly Exception? _exceptionALever;

        public FakeServiceLicenceAppareil(bool estBloque)
            : this(new StatutLicenceApiDto(estBloque ? StatutLicenceAppareil.Refuse : StatutLicenceAppareil.Autorise, estBloque))
        {
        }

        public FakeServiceLicenceAppareil(StatutLicenceApiDto statut) => _statut = statut;

        public FakeServiceLicenceAppareil(Exception exceptionALever) => _exceptionALever = exceptionALever;

        public Task<StatutLicenceApiDto> EnregistrerContactEtObtenirStatutAsync(
            Guid appareilId, string nomAppareil, string typeAppareil, string? empreinteMaterielle, CancellationToken ct) =>
            _exceptionALever is not null
                ? Task.FromException<StatutLicenceApiDto>(_exceptionALever)
                : Task.FromResult(_statut!);
    }

    /// <summary>Base locale SQLite jetable (même patron que ServiceAuthLocaleTests.CreerContexte/
    /// StockageLicenceTests.CreerBase) — utilisée par VerifierLicenceAppareilAsync via le
    /// paramètre ouvrirContexteLocal injecté dans ConnexionViewModel, jamais la vraie base de
    /// production (GenieSoftLocalDbContext.OuvrirBaseParDefaut) depuis ces tests.</summary>
    private static (string Chemin, GenieSoftLocalDbContext Contexte) CreerContexteLicenceDeTest()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-connexion-licence-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return (chemin, contexte);
    }

    private static ConnexionViewModel CreerViewModel(
        IServiceAuthentification enLigne, IServiceAuthentification repliLocal,
        IServiceRestaurationSessionLocale? restauration = null, IServiceSessionPersistante? sessionPersistante = null,
        IEtablissementRepository? etablissement = null, IAnneeScolaireRepository? anneesScolaires = null,
        IJournalSynchronisationRepository? journalSynchronisation = null,
        IServiceLicenceAppareil? serviceLicence = null, Func<GenieSoftLocalDbContext>? ouvrirContexteLocal = null)
    {
        var vm = new ConnexionViewModel(
            enLigne, repliLocal,
            restauration ?? new FakeServiceRestaurationSessionLocale(),
            sessionPersistante ?? new FakeServiceSessionPersistante(),
            etablissement ?? new FakeEtablissementRepository(),
            anneesScolaires ?? new FakeAnneeScolaireRepository(),
            journalSynchronisation ?? new FakeJournalSynchronisationRepository(),
            serviceLicence ?? new FakeServiceLicenceAppareil(estBloque: false),
            ouvrirContexteLocal ?? (() => CreerContexteLicenceDeTest().Contexte));
        vm.Identifiant = "test.local";
        vm.MotDePasse = "MotDePasseSolide123!";
        return vm;
    }

    // Plafond de 10 s (1000 x 10 ms) et non 1 s : depuis la licence d'appareil, la restauration de
    // session ouvre un contexte SQLite neuf (EnsureCreated du modèle complet) avant de lever
    // ConnexionReussie, ce qui dépasse 1 s à froid sur un disque lent. La boucle sort dès que la
    // condition est vraie — ce plafond ne ralentit donc aucun test qui passe.
    private static async Task AttendreAsync(Func<bool> pret)
    {
        for (var i = 0; i < 1000 && !pret(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task SeConnecter_reussit_en_ligne_sans_tenter_le_repli_local()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest();
            var repliLocal = new ServiceAuthentificationDeTest();
            var vm = CreerViewModel(enLigne, repliLocal, sessionPersistante: new FakeServiceSessionPersistante());
            var connexionReussieLevee = false;
            vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.True(connexionReussieLevee);
            Assert.Equal(1, enLigne.NombreAppels);
            Assert.Equal(0, repliLocal.NombreAppels);
            Assert.False(vm.ErreurVisible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task SeConnecter_rejet_explicite_n_essaie_pas_le_repli_local()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest(new ConnexionEchoueeException("Identifiants invalides."));
            var repliLocal = new ServiceAuthentificationDeTest();
            var vm = CreerViewModel(enLigne, repliLocal);

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.Equal(0, repliLocal.NombreAppels);
            Assert.True(vm.ErreurVisible);
            Assert.Equal("Identifiants invalides.", vm.ErreurMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task SeConnecter_indisponibilite_reseau_tente_le_repli_local_et_reussit()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest(new ConnexionReseauIndisponibleException("Impossible de joindre le serveur."));
            var repliLocal = new ServiceAuthentificationDeTest();
            var vm = CreerViewModel(enLigne, repliLocal);
            var connexionReussieLevee = false;
            vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.Equal(1, repliLocal.NombreAppels);
            Assert.True(connexionReussieLevee);
            Assert.False(vm.ErreurVisible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task SeConnecter_indisponibilite_reseau_puis_echec_du_repli_local_affiche_une_erreur()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest(new ConnexionReseauIndisponibleException("Impossible de joindre le serveur."));
            var repliLocal = new ServiceAuthentificationDeTest(new ConnexionEchoueeException("Identifiants invalides."));
            var vm = CreerViewModel(enLigne, repliLocal);

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.Equal(1, repliLocal.NombreAppels);
            Assert.True(vm.ErreurVisible);
            // Les deux causes sont dites : le serveur injoignable d'abord (la vraie raison), puis le refus hors ligne. Avant, seul
            // « Identifiant ou mot de passe incorrect » s'affichait, ce qui égarait sur un poste neuf (signalé le 2026-10-24).
            Assert.Equal("Serveur injoignable", vm.ErreurTitre);
            Assert.Contains("Impossible de joindre le serveur.", vm.ErreurMessage);
            Assert.Contains("Identifiants invalides.", vm.ErreurMessage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Une_connexion_qui_tarde_explique_que_le_serveur_se_reveille_peut_etre_puis_le_message_disparait()
    {
        try
        {
            var lente = new ServiceAuthentificationLente();
            var vm = CreerViewModel(lente, new ServiceAuthentificationDeTest());
            vm.DelaiAvantIndicationAttente = TimeSpan.FromMilliseconds(50);

            var connexion = vm.SeConnecterCommand.ExecuteAsync(null);
            await Task.Delay(300, TestContext.Current.CancellationToken);
            Assert.Equal(ConnexionViewModel.MessageAttenteServeur, vm.IndicationAttente);

            lente.Reponse.SetResult();
            await connexion;
            Assert.Null(vm.IndicationAttente);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task SeConnecter_avec_rester_connecte_coche_persiste_la_session()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest();
            var sessionPersistante = new FakeServiceSessionPersistante();
            var vm = CreerViewModel(enLigne, new ServiceAuthentificationDeTest(), sessionPersistante: sessionPersistante);
            vm.ResterConnecte = true;

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.Equal(enLigne.UtilisateurIdOuverte, sessionPersistante.UtilisateurIdPersiste);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task SeConnecter_avec_rester_connecte_decoche_efface_toute_session_persistee()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest();
            var sessionPersistante = new FakeServiceSessionPersistante();
            var vm = CreerViewModel(enLigne, new ServiceAuthentificationDeTest(), sessionPersistante: sessionPersistante);
            vm.ResterConnecte = false;

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.Null(sessionPersistante.UtilisateurIdPersiste);
            Assert.Equal(1, sessionPersistante.NombreEffacements);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task SeConnecter_quand_le_mot_de_passe_doit_etre_change_ne_persiste_jamais_la_session()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest(doitChangerMotDePasse: true);
            var sessionPersistante = new FakeServiceSessionPersistante();
            var vm = CreerViewModel(enLigne, new ServiceAuthentificationDeTest(), sessionPersistante: sessionPersistante);
            vm.ResterConnecte = true;

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.Null(sessionPersistante.UtilisateurIdPersiste);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Au_demarrage_une_session_persistee_valide_est_restauree_silencieusement()
    {
        try
        {
            var utilisateurId = Guid.NewGuid();
            var sessionPersistante = new FakeServiceSessionPersistante();
            await sessionPersistante.EnregistrerAsync(utilisateurId, CancellationToken.None);
            var restauration = new FakeServiceRestaurationSessionLocale { Resultat = ResultatRestaurationSession.SessionRestauree };
            var connexionReussieLevee = false;

            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                restauration: restauration, sessionPersistante: sessionPersistante);
            vm.ConnexionReussie += (_, _) => connexionReussieLevee = true;

            await AttendreAsync(() => connexionReussieLevee);

            Assert.True(connexionReussieLevee);
            Assert.Equal(utilisateurId, restauration.UtilisateurIdRecu);
            Assert.False(vm.ErreurVisible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Au_demarrage_un_compte_desactive_depuis_affiche_un_message_dedie_et_efface_la_session()
    {
        try
        {
            var sessionPersistante = new FakeServiceSessionPersistante();
            await sessionPersistante.EnregistrerAsync(Guid.NewGuid(), CancellationToken.None);
            var restauration = new FakeServiceRestaurationSessionLocale { Resultat = ResultatRestaurationSession.CompteDesactive };

            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                restauration: restauration, sessionPersistante: sessionPersistante);

            await AttendreAsync(() => vm.ErreurVisible);

            Assert.Equal("Compte désactivé", vm.ErreurTitre);
            Assert.Contains("désactivé", vm.ErreurMessage);
            Assert.Null(sessionPersistante.UtilisateurIdPersiste);
            Assert.False(SessionUtilisateur.EstConnecte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Au_demarrage_sans_session_persistee_aucune_restauration_n_est_tentee()
    {
        try
        {
            var restauration = new FakeServiceRestaurationSessionLocale();
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(), restauration: restauration);

            await AttendreAsync(() => vm.NomEtablissement != "…");

            Assert.Null(restauration.UtilisateurIdRecu);
            Assert.False(vm.ErreurVisible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Le_panneau_etablissement_reflete_le_nom_la_ville_et_l_annee_scolaire_en_cours()
    {
        try
        {
            var etablissement = new FakeEtablissementRepository
            {
                Etablissement = new EtablissementApiDto(
                    Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Public, "Niamey", "Niamey",
                    null, null, null, null, null, null, 10m, 5, 45, false, true),
            };
            var annees = new FakeAnneeScolaireRepository
            {
                Annees = [new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", DateTime.Today.AddMonths(-1), DateTime.Today.AddMonths(8))],
            };
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                etablissement: etablissement, anneesScolaires: annees);

            await AttendreAsync(() => vm.NomEtablissement != "…");

            Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissement);
            Assert.Equal("Niamey, Niamey · Année scolaire 2026-2027", vm.LocalisationEtablissement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Etablissement_introuvable_en_local_replie_sur_un_libelle_generique_sans_erreur()
    {
        try
        {
            var etablissement = new FakeEtablissementRepository { Etablissement = null };
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(), etablissement: etablissement);

            await AttendreAsync(() => vm.NomEtablissement != "…");

            Assert.Equal("Établissement", vm.NomEtablissement);
            Assert.False(vm.ErreurVisible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Derniere_synchronisation_reelle_est_affichee_quand_elle_existe()
    {
        try
        {
            var journal = new FakeJournalSynchronisationRepository { DerniereSynchronisation = new DateTime(2026, 9, 30, 7, 42, 0, DateTimeKind.Utc) };
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(), journalSynchronisation: journal);

            await AttendreAsync(() => vm.TexteDerniereSynchronisation.Length > 0);

            Assert.StartsWith("Synchronisé le ", vm.TexteDerniereSynchronisation);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Aucune_synchronisation_jamais_effectuee_affiche_un_message_honnete()
    {
        try
        {
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest());

            await AttendreAsync(() => vm.TexteDerniereSynchronisation.Length > 0);

            Assert.Equal("Aucune synchronisation effectuée.", vm.TexteDerniereSynchronisation);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConnexionAsync_bloque_si_lapi_renvoie_un_appareil_bloque()
    {
        try
        {
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                serviceLicence: new FakeServiceLicenceAppareil(estBloque: true));

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.True(vm.EstAppareilBloque);
            Assert.NotNull(vm.MessageBlocageAppareil);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConnexionAsync_nest_pas_bloque_si_lapi_renvoie_un_appareil_autorise()
    {
        try
        {
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                serviceLicence: new FakeServiceLicenceAppareil(estBloque: false));

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.False(vm.EstAppareilBloque);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConnexionAsync_appareil_inconnu_du_serveur_nest_pas_traite_comme_hors_ligne()
    {
        // Avec l'ancien endpoint (lecture seule), un appareil jamais vu par le serveur
        // renvoyait un 404 traduit en AppelApiEchoueException, donc un repli hors-ligne —
        // c'était le bug C1 : un poste tout neuf ne pouvait jamais s'enregistrer. Avec le
        // nouvel endpoint register-or-touch (Tâche 15/16), le serveur enregistre l'appareil
        // à la volée et renvoie son statut initial (EnAttente, non bloqué) au lieu d'échouer.
        try
        {
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                serviceLicence: new FakeServiceLicenceAppareil(new StatutLicenceApiDto(StatutLicenceAppareil.EnAttente, false)));

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.False(vm.EstAppareilBloque);
            Assert.Null(vm.MessageBlocageAppareil);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConnexionAsync_hors_ligne_tolere_une_derniere_confirmation_de_moins_de_14_jours()
    {
        var (chemin, contexte) = CreerContexteLicenceDeTest();
        try
        {
            var maintenant = DateTime.UtcNow;
            await StockageLicence.EcrireAsync(contexte, StatutLicenceAppareil.Autorise.ToString(), maintenant.AddDays(-10), CancellationToken.None);

            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                serviceLicence: new FakeServiceLicenceAppareil(new HttpRequestException("Hors ligne.")),
                ouvrirContexteLocal: () => contexte);

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.False(vm.EstAppareilBloque);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecter_etablissement_suspendu_signale_la_suspension_sans_afficher_le_bandeau_d_erreur()
    {
        try
        {
            var enLigne = new ServiceAuthentificationDeTest(new EtablissementSuspenduException("Établissement suspendu. Contactez le support."));
            var repliLocal = new ServiceAuthentificationDeTest();
            var vm = CreerViewModel(enLigne, repliLocal);
            var etablissementSuspenduLeve = false;
            vm.EtablissementSuspendu += (_, _) => etablissementSuspenduLeve = true;

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.True(etablissementSuspenduLeve);
            Assert.True(vm.EstEtablissementSuspendu);
            Assert.Equal("Établissement suspendu. Contactez le support.", vm.MessageSuspensionEtablissement);
            Assert.Equal(0, repliLocal.NombreAppels);
            Assert.False(vm.ErreurVisible);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConnexionAsync_hors_ligne_bloque_apres_14_jours_sans_confirmation()
    {
        var (chemin, contexte) = CreerContexteLicenceDeTest();
        try
        {
            var maintenant = DateTime.UtcNow;
            await StockageLicence.EcrireAsync(contexte, StatutLicenceAppareil.Autorise.ToString(), maintenant.AddDays(-15), CancellationToken.None);

            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                serviceLicence: new FakeServiceLicenceAppareil(new HttpRequestException("Hors ligne.")),
                ouvrirContexteLocal: () => contexte);

            await vm.SeConnecterCommand.ExecuteAsync(null);

            Assert.True(vm.EstAppareilBloque);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    // ---------- Motif du blocage (RAPPORT.md §98) : la CAUSE change le message, jamais la décision de bloquer ----------

    /// <summary>Répond dans l'ordre donné (une exception à lever, ou un statut), puis répète la dernière réponse : sert à vérifier
    /// qu'un blocage ne survit pas à une vérification réussie.</summary>
    private sealed class FakeServiceLicenceEnSequence(params object[] reponses) : IServiceLicenceAppareil
    {
        private int _appel;

        public Task<StatutLicenceApiDto> EnregistrerContactEtObtenirStatutAsync(
            Guid appareilId, string nomAppareil, string typeAppareil, string? empreinteMaterielle, CancellationToken ct)
        {
            var reponse = reponses[Math.Min(_appel++, reponses.Length - 1)];
            return reponse is Exception exception
                ? Task.FromException<StatutLicenceApiDto>(exception)
                : Task.FromResult((StatutLicenceApiDto)reponse);
        }
    }

    private static async Task AvecBaseDeLicenceAsync(Func<string, GenieSoftLocalDbContext, Task> corps)
    {
        var (chemin, contexte) = CreerContexteLicenceDeTest();
        try
        {
            await corps(chemin, contexte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    private static async Task<ConnexionViewModel> SeConnecterAvecLicenceAsync(IServiceLicenceAppareil licence, GenieSoftLocalDbContext contexte)
    {
        var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
            serviceLicence: licence, ouvrirContexteLocal: () => contexte);
        await vm.SeConnecterCommand.ExecuteAsync(null);
        return vm;
    }

    [Fact]
    public Task ConnexionAsync_erreur_du_serveur_sans_confirmation_bloque_et_donne_le_code_au_lieu_de_parler_d_internet() =>
        AvecBaseDeLicenceAsync(async (_, contexte) =>
        {
            var vm = await SeConnecterAvecLicenceAsync(
                new FakeServiceLicenceAppareil(new AppelApiEchoueException("L'Api a répondu avec une erreur (500).", 500)), contexte);

            Assert.True(vm.EstAppareilBloque);
            Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, vm.TitreBlocageAppareil);
            Assert.Contains("(code 500)", vm.MessageBlocageAppareil);
            Assert.DoesNotContain("internet", vm.MessageBlocageAppareil);
        });

    [Fact]
    public Task ConnexionAsync_reseau_coupe_sans_confirmation_bloque_en_demandant_de_reconnecter_internet() =>
        AvecBaseDeLicenceAsync(async (_, contexte) =>
        {
            var vm = await SeConnecterAvecLicenceAsync(new FakeServiceLicenceAppareil(new HttpRequestException("Hors ligne.")), contexte);

            Assert.True(vm.EstAppareilBloque);
            Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, vm.TitreBlocageAppareil);
            Assert.Equal(MotifBlocageLicence.MessageReseau, vm.MessageBlocageAppareil);
        });

    [Fact]
    public Task ConnexionAsync_erreur_inattendue_sans_confirmation_bloque_avec_le_message_d_erreur_inattendue() =>
        AvecBaseDeLicenceAsync(async (_, contexte) =>
        {
            var vm = await SeConnecterAvecLicenceAsync(
                new FakeServiceLicenceAppareil(new InvalidOperationException("Réponse vide de l'Api de statut de licence.")), contexte);

            Assert.True(vm.EstAppareilBloque);
            Assert.Equal(MotifBlocageLicence.TitreVerificationImpossible, vm.TitreBlocageAppareil);
            Assert.Equal(MotifBlocageLicence.MessageErreurInattendue, vm.MessageBlocageAppareil);
        });

    [Fact]
    public Task ConnexionAsync_erreur_du_serveur_avec_confirmation_recente_ne_bloque_toujours_pas() =>
        AvecBaseDeLicenceAsync(async (_, contexte) =>
        {
            // La tolérance hors ligne de 14 jours ne dépend pas de la cause : seule la formulation du blocage a changé.
            await StockageLicence.EcrireAsync(contexte, StatutLicenceAppareil.Autorise.ToString(), DateTime.UtcNow.AddDays(-10), CancellationToken.None);

            var vm = await SeConnecterAvecLicenceAsync(
                new FakeServiceLicenceAppareil(new AppelApiEchoueException("L'Api a répondu avec une erreur (500).", 500)), contexte);

            Assert.False(vm.EstAppareilBloque);
            Assert.Null(vm.TitreBlocageAppareil);
            Assert.Null(vm.MessageBlocageAppareil);
        });

    [Fact]
    public Task ConnexionAsync_un_vrai_refus_du_serveur_garde_le_titre_poste_non_autorise() =>
        AvecBaseDeLicenceAsync(async (_, contexte) =>
        {
            var vm = await SeConnecterAvecLicenceAsync(new FakeServiceLicenceAppareil(estBloque: true), contexte);

            Assert.True(vm.EstAppareilBloque);
            Assert.Equal("Poste non autorisé", vm.TitreBlocageAppareil);
            Assert.Equal(MotifBlocageLicence.MessageRefus, vm.MessageBlocageAppareil);
        });

    [Fact]
    public Task ConnexionAsync_un_blocage_ne_survit_pas_a_une_verification_reussie() =>
        AvecBaseDeLicenceAsync(async (chemin, _) =>
        {
            // Première connexion : le serveur répond 500 (poste bloqué). Seconde : tout va bien. Aucun titre ni message périmé ne doit rester.
            var licence = new FakeServiceLicenceEnSequence(
                new AppelApiEchoueException("L'Api a répondu avec une erreur (500).", 500),
                new StatutLicenceApiDto(StatutLicenceAppareil.Autorise, false));
            var vm = CreerViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(),
                serviceLicence: licence,
                ouvrirContexteLocal: () => new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)));

            await vm.SeConnecterCommand.ExecuteAsync(null);
            Assert.True(vm.EstAppareilBloque);
            Assert.NotNull(vm.TitreBlocageAppareil);

            await vm.SeConnecterCommand.ExecuteAsync(null);
            Assert.False(vm.EstAppareilBloque);
            Assert.Null(vm.TitreBlocageAppareil);
            Assert.Null(vm.MessageBlocageAppareil);
        });

    [Fact]
    public async Task Les_documents_legaux_se_lisent_depuis_l_ecran_de_connexion()
    {
        var modale = new FausseModale();
        var vm = new ConnexionViewModel(new ServiceAuthentificationDeTest(), new ServiceAuthentificationDeTest(), new FakeServiceRestaurationSessionLocale(),
            new FakeServiceSessionPersistante(), new FakeEtablissementRepository(), new FakeAnneeScolaireRepository(),
            new FakeJournalSynchronisationRepository(), new FakeServiceLicenceAppareil(estBloque: false), () => CreerContexteLicenceDeTest().Contexte)
        {
            Modale = modale,
        };

        await vm.LireConditionsUtilisationCommand.ExecuteAsync(null);
        Assert.Equal("Conditions d'utilisation", Assert.IsType<GenieSoft.Client.ViewModels.Modals.DocumentLegalViewModel>(modale.DerniereOuverte).Titre);

        await vm.LirePolitiqueConfidentialiteCommand.ExecuteAsync(null);
        Assert.Equal("Politique de confidentialité", Assert.IsType<GenieSoft.Client.ViewModels.Modals.DocumentLegalViewModel>(modale.DerniereOuverte).Titre);

        // Guide d'utilisation (2026-10-28) : utile dès le premier lancement, avant toute connexion.
        await vm.LireGuideUtilisationCommand.ExecuteAsync(null);
        Assert.IsType<GenieSoft.Client.ViewModels.Modals.GuideUtilisationViewModel>(modale.DerniereOuverte);
    }
}
