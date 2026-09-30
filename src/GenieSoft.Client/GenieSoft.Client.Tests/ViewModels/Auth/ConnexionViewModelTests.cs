using System.Collections.Generic;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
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

    private static ConnexionViewModel CreerViewModel(
        IServiceAuthentification enLigne, IServiceAuthentification repliLocal,
        IServiceRestaurationSessionLocale? restauration = null, IServiceSessionPersistante? sessionPersistante = null,
        IEtablissementRepository? etablissement = null, IAnneeScolaireRepository? anneesScolaires = null,
        IJournalSynchronisationRepository? journalSynchronisation = null)
    {
        var vm = new ConnexionViewModel(
            enLigne, repliLocal,
            restauration ?? new FakeServiceRestaurationSessionLocale(),
            sessionPersistante ?? new FakeServiceSessionPersistante(),
            etablissement ?? new FakeEtablissementRepository(),
            anneesScolaires ?? new FakeAnneeScolaireRepository(),
            journalSynchronisation ?? new FakeJournalSynchronisationRepository());
        vm.Identifiant = "test.local";
        vm.MotDePasse = "MotDePasseSolide123!";
        return vm;
    }

    private static async Task AttendreAsync(Func<bool> pret)
    {
        for (var i = 0; i < 100 && !pret(); i++) await Task.Delay(10);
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
            Assert.Equal("Identifiants invalides.", vm.ErreurMessage);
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
}
