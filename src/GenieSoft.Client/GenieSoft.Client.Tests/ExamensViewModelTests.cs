using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Examens;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le rebranchement du 2026-09-21 (recommandation UX/UI validée) :
/// ExamensViewModel/SessionExamenPanneauViewModel remplacent la maquette
/// figée (4+2 candidats littéraux, stepper toujours dans le même état) par
/// de vraies sessions/candidats (GET/POST api/sessions-examen).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ExamensViewModelTests
{
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdClasse3A = Guid.NewGuid();
    private static readonly Guid IdClasseTerm = Guid.NewGuid();
    private static readonly Guid IdEleve1 = Guid.NewGuid();
    private static readonly Guid IdEleve2 = Guid.NewGuid();

    private static readonly AnneeScolaireApiDto Annee = new(IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private static readonly ClasseApiDto Classe3A = new(IdClasse3A, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null);
    private static readonly ClasseApiDto ClasseTerm = new(IdClasseTerm, "Terminale A", Guid.NewGuid(), null, IdAnnee, 30, CycleApi.Lycee, TypeEnseignementApi.General, null);
    private static readonly EleveApiDto Eleve1 = new(IdEleve1, "NE-0104", "Rakia", "Halidou", Guid.NewGuid(), true);
    private static readonly EleveApiDto Eleve2 = new(IdEleve2, "NE-0271", "Ibrahim", "Moussa", Guid.NewGuid(), true);

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([Annee]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([Classe3A, ClasseTerm]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Eleve1, Eleve2]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Niveaux associés à Classe3A (BEPC) et ClasseTerm (Baccalauréat)
    /// — ces deux types restent toujours visibles (TypesGeneralToujoursVisibles)
    /// même sans cette association ; elle sert surtout à vérifier le filtrage
    /// de ClassesEligibles dans les tests dédiés ci-dessous.</summary>
    private sealed class FakeNiveauClasseRepository(IReadOnlyList<NiveauClasseApiDto>? niveauxSupplementaires = null) : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>([
            new(Classe3A.NiveauClasseId, "3ème", CycleApi.College, TypeExamenApi.Bepc),
            new(ClasseTerm.NiveauClasseId, "Terminale", CycleApi.Lycee, TypeExamenApi.Baccalaureat),
            .. niveauxSupplementaires ?? [],
        ]);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Reproduit le comportement serveur pertinent pour ces tests
    /// (SessionsExamenController/EnregistrerResultatCandidatHandler) : chaque
    /// écriture met réellement à jour l'état interne, y compris le passage
    /// automatique à ResultatsRecus dès que tous les candidats sont traités.</summary>
    private sealed class FakeSessionExamenRepository : ISessionExamenRepository
    {
        public List<SessionExamenApiDto> Sessions { get; } = [];
        public Dictionary<Guid, List<CandidatExamenApiDto>> CandidatsParSession { get; } = [];
        public Exception? EchecProchainAppel { get; set; }

        /// <summary>Point 12.3 : candidats que le "serveur" simulé considère comme
        /// détectés pour une session — vide par défaut (comportement de la plupart
        /// des tests existants, qui n'exercent pas ce point), rempli explicitement
        /// par les tests dédiés à la détection.</summary>
        public Dictionary<Guid, List<CandidatExamenApiDto>> CandidatsDetectesParSession { get; } = [];

        /// <summary>Point 12.2 : candidats que le "serveur" simulé ajoute pour une
        /// classe donnée lors d'AjouterClasseAsync — vide par défaut.</summary>
        public Dictionary<Guid, List<CandidatExamenApiDto>> CandidatsAAjouterParClasse { get; } = [];

        public Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<SessionExamenApiDto>>([.. Sessions]);

        public Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct) => Task.FromResult<IReadOnlyList<CandidatExamenApiDto>>([.. CandidatsParSession[sessionId]]);

        public Task<Guid> CreerSessionExamenAsync(CreerSessionExamenApiRequest requete, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }

            var id = Guid.NewGuid();
            Sessions.Add(new SessionExamenApiDto(id, requete.Type, requete.AnneeScolaireId, EtapeSessionExamenApi.ListeConstituee));
            CandidatsParSession[id] = [];
            return Task.FromResult(id);
        }

        public Task ExporterListeCandidatsAsync(Guid sessionId, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }
            RemplacerEtape(sessionId, EtapeSessionExamenApi.Transmise);
            return Task.CompletedTask;
        }

        public Task MarquerCandidatsConvoquesAsync(Guid sessionId, CancellationToken ct)
        {
            RemplacerEtape(sessionId, EtapeSessionExamenApi.Convoques);
            return Task.CompletedTask;
        }

        public Task EnregistrerResultatCandidatAsync(Guid sessionId, Guid candidatId, ResultatExamenApi resultat, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }

            var candidats = CandidatsParSession[sessionId];
            var index = candidats.FindIndex(c => c.Id == candidatId);
            candidats[index] = candidats[index] with { Resultat = resultat };
            if (candidats.All(c => c.Resultat != ResultatExamenApi.EnAttente))
                RemplacerEtape(sessionId, EtapeSessionExamenApi.ResultatsRecus);
            return Task.CompletedTask;
        }

        private void RemplacerEtape(Guid sessionId, EtapeSessionExamenApi etape)
        {
            var index = Sessions.FindIndex(s => s.Id == sessionId);
            Sessions[index] = Sessions[index] with { Etape = etape };
        }

        public Task AnnulerTransmissionAsync(Guid sessionId, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }
            RemplacerEtape(sessionId, EtapeSessionExamenApi.ListeConstituee);
            return Task.CompletedTask;
        }

        public Task AnnulerConvocationAsync(Guid sessionId, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }
            RemplacerEtape(sessionId, EtapeSessionExamenApi.Transmise);
            return Task.CompletedTask;
        }

        public Task<int> AjouterClasseAsync(Guid sessionId, Guid classeId, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }

            var nouveaux = CandidatsAAjouterParClasse.TryGetValue(classeId, out var liste) ? liste : [];
            if (nouveaux.Count == 0)
                throw new GenieSoft.Domain.Exceptions.DomainException("Aucun nouvel élève actif trouvé dans cette classe.");

            CandidatsParSession[sessionId].AddRange(nouveaux);
            return Task.FromResult(nouveaux.Count);
        }

        public Task<IReadOnlyList<NouveauCandidatDetecteApiDto>> ObtenirCandidatsDetectesAsync(Guid sessionId, CancellationToken ct)
        {
            var candidats = CandidatsDetectesParSession.TryGetValue(sessionId, out var liste) ? liste : [];
            return Task.FromResult<IReadOnlyList<NouveauCandidatDetecteApiDto>>(
                candidats.Select(c => new NouveauCandidatDetecteApiDto(c.EleveId, c.ClasseId)).ToList());
        }

        public Task<int> AjouterCandidatsDetectesAsync(Guid sessionId, CancellationToken ct)
        {
            if (EchecProchainAppel is { } echec) { EchecProchainAppel = null; throw echec; }

            var detectes = CandidatsDetectesParSession.TryGetValue(sessionId, out var liste) ? liste : [];
            if (detectes.Count == 0)
                throw new GenieSoft.Domain.Exceptions.DomainException("Aucun nouveau candidat détecté.");

            CandidatsParSession[sessionId].AddRange(detectes);
            CandidatsDetectesParSession[sessionId] = [];
            return Task.FromResult(detectes.Count);
        }
    }

    /// <summary>Droits de chaque étape d'une session : depuis le 2026-10-30, les actions du panneau les exigent pour s'afficher.</summary>
    private static readonly string[] DroitsExamen =
    [
        CodesPermission.SessionExamenCreer, CodesPermission.SessionExamenTransmettre, CodesPermission.SessionExamenConvoquer,
        CodesPermission.CandidatExamenEnregistrerResultat,
    ];

    private static ExamensViewModel CreerViewModel(FakeSessionExamenRepository service, INiveauClasseRepository? niveaux = null)
        => new(new FakeAnneeScolaireRepository(), new FakeClasseRepository(), new FakeEleveRepository(), service, niveaux ?? new FakeNiveauClasseRepository());

    private static async Task AttendreChargementAsync(ExamensViewModel vm)
    {
        for (var i = 0; i < 500 && (vm.EstChargement || vm.Panneaux.Count == 0); i++) await Task.Delay(10);
    }

    private static SessionExamenPanneauViewModel Bepc(ExamensViewModel vm) => vm.Panneaux.Single(p => p.Type == TypeExamenApi.Bepc);
    private static SessionExamenPanneauViewModel Bac(ExamensViewModel vm) => vm.Panneaux.Single(p => p.Type == TypeExamenApi.Baccalaureat);

    [Fact]
    public async Task Sans_session_les_deux_panneaux_proposent_den_creer_une()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var vm = CreerViewModel(new FakeSessionExamenRepository());
            await AttendreChargementAsync(vm);

            Assert.Null(Bepc(vm).Session);
            Assert.Null(Bac(vm).Session);
            Assert.Equal("Aucune session", vm.TexteSessionsActives);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Une_session_existante_charge_ses_candidats_et_le_bon_etat_du_stepper()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Transmise));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.NotNull(Bepc(vm).Session);
            Assert.Single(Bepc(vm).Candidats);
            Assert.Equal("Rakia Halidou", Bepc(vm).Candidats[0].Nom);
            Assert.True(Bepc(vm).Etape2Courant);
            Assert.True(Bepc(vm).PeutConvoquer);
            Assert.False(Bepc(vm).PeutExporter);
            Assert.Null(Bac(vm).Session);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task MarquerAdmis_enregistre_le_resultat_et_fait_passer_la_session_a_resultats_recus_une_fois_tous_traites()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            var candidat1Id = Guid.NewGuid();
            var candidat2Id = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Convoques));
            service.CandidatsParSession[sessionId] =
            [
                new(candidat1Id, IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente),
                new(candidat2Id, IdEleve2, IdClasse3A, ResultatExamenApi.EnAttente),
            ];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Assert.True(Bepc(vm).PeutEnregistrerResultat);

            var ligne1 = Bepc(vm).Candidats.Single(c => c.Id == candidat1Id);
            await vm.MarquerAdmisCommand.ExecuteAsync(ligne1);

            Assert.True(Bepc(vm).Etape3Courant, "un seul candidat traité : la session doit rester à l'étape Convoqués");

            var ligne2 = Bepc(vm).Candidats.Single(c => c.Id == candidat2Id);
            await vm.MarquerAjourneCommand.ExecuteAsync(ligne2);

            Assert.True(Bepc(vm).Etape4Fait, "les deux candidats sont traités : la session doit passer à Résultats reçus");
            Assert.True(Bepc(vm).Candidats.Single(c => c.Id == candidat1Id).EstAdmis);
            Assert.True(Bepc(vm).Candidats.Single(c => c.Id == candidat2Id).EstAjourne);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task MarquerAdmis_resout_le_bon_panneau_quand_bepc_et_bac_ont_chacun_une_session()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionBepc = Guid.NewGuid();
            var sessionBac = Guid.NewGuid();
            var candidatBacId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionBepc, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Convoques));
            service.Sessions.Add(new SessionExamenApiDto(sessionBac, TypeExamenApi.Baccalaureat, IdAnnee, EtapeSessionExamenApi.Convoques));
            service.CandidatsParSession[sessionBepc] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];
            service.CandidatsParSession[sessionBac] = [new(candidatBacId, IdEleve2, IdClasseTerm, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            var ligneBac = Bac(vm).Candidats.Single(c => c.Id == candidatBacId);
            await vm.MarquerAdmisCommand.ExecuteAsync(ligneBac);

            Assert.True(Bac(vm).Candidats.Single(c => c.Id == candidatBacId).EstAdmis);
            Assert.True(Bepc(vm).Candidats[0].Resultat == ResultatExamenApi.EnAttente, "le panneau BEPC ne doit pas être affecté");
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ConstruireExportCsv_liste_les_candidats_du_panneau()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            var (nomFichier, contenu) = Bepc(vm).ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.Contains("candidats-bepc-", nomFichier);
            Assert.Contains("NE-0104;Halidou;Rakia;3ème A", texte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ConfirmerExportAsync_transmet_la_liste_et_recharge_letape()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Assert.True(Bepc(vm).PeutExporter);

            await Bepc(vm).ConfirmerExportAsync();

            Assert.True(Bepc(vm).Etape2Courant);
            Assert.True(Bepc(vm).PeutConvoquer);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task VoirStatistiques_demande_la_navigation_vers_lecran_statistiques()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var vm = CreerViewModel(new FakeSessionExamenRepository());
            await AttendreChargementAsync(vm);

            string? cible = null;
            vm.NavigationDemandee += (_, cle) => cible = cle;
            vm.VoirStatistiquesCommand.Execute(null);

            Assert.Equal("statistiques", cible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new ExamensViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Audit §59 — BEPC et Baccalauréat restent toujours visibles
    /// (enseignement général), mais un examen professionnel (CAP/BEP/Bac
    /// Pro/BTS) ne doit apparaître que si l'établissement l'a réellement
    /// configuré : pas 4 onglets vides pour une école purement générale.</summary>
    [Fact]
    public async Task Un_examen_professionnel_non_configure_napparait_pas()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var vm = CreerViewModel(new FakeSessionExamenRepository());
            await AttendreChargementAsync(vm);

            Assert.DoesNotContain(vm.Panneaux, p => p.Type == TypeExamenApi.Cap);
            Assert.Contains(vm.Panneaux, p => p.Type == TypeExamenApi.Bepc);
            Assert.Contains(vm.Panneaux, p => p.Type == TypeExamenApi.Baccalaureat);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_examen_professionnel_configure_sur_un_niveau_apparait()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var niveaux = new FakeNiveauClasseRepository([new(Guid.NewGuid(), "CAP 2ème année", CycleApi.Lycee, TypeExamenApi.Cap)]);
            var vm = CreerViewModel(new FakeSessionExamenRepository(), niveaux);
            await AttendreChargementAsync(vm);

            Assert.Contains(vm.Panneaux, p => p.Type == TypeExamenApi.Cap);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>ClassesEligibles ne doit plus proposer toutes les classes de
    /// l'année indifféremment pour BEPC et Bac — seulement celles dont le
    /// niveau est associé au type d'examen de CE panneau précis.</summary>
    [Fact]
    public async Task ClassesEligibles_est_filtre_par_niveau_associe_a_ce_type_dexamen()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var vm = CreerViewModel(new FakeSessionExamenRepository());
            await AttendreChargementAsync(vm);

            Assert.Equal([IdClasse3A], Bepc(vm).ClassesEligibles.Select(c => c.Id));
            Assert.Equal([IdClasseTerm], Bac(vm).ClassesEligibles.Select(c => c.Id));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Recherche_filtre_les_candidats_affiches_sans_toucher_au_compte_total()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] =
            [
                new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente),
                new(Guid.NewGuid(), IdEleve2, IdClasse3A, ResultatExamenApi.EnAttente),
            ];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            Bepc(vm).TexteRecherche = "Rakia";

            Assert.Equal(2, Bepc(vm).Candidats.Count);
            Assert.Single(Bepc(vm).CandidatsAffiches);
            Assert.Equal("Rakia Halidou", Bepc(vm).CandidatsAffiches[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Filtre_resultat_ne_garde_que_les_candidats_du_resultat_choisi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            var candidat1Id = Guid.NewGuid();
            var candidat2Id = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ResultatsRecus));
            service.CandidatsParSession[sessionId] =
            [
                new(candidat1Id, IdEleve1, IdClasse3A, ResultatExamenApi.Admis),
                new(candidat2Id, IdEleve2, IdClasse3A, ResultatExamenApi.Ajourne),
            ];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            Bepc(vm).OptionResultatSelectionnee = Bepc(vm).OptionsResultat.Single(o => o.Valeur == ResultatExamenApi.Ajourne);

            Assert.Single(Bepc(vm).CandidatsAffiches);
            Assert.Equal(candidat2Id, Bepc(vm).CandidatsAffiches[0].Id);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Pagination_decoupe_les_candidats_par_20_et_les_boutons_sont_bornes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] =
                Enumerable.Range(0, 25).Select(_ => new CandidatExamenApiDto(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)).ToList();

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.Equal(2, Bepc(vm).NombreDePages);
            Assert.Equal(20, Bepc(vm).CandidatsAffiches.Count);
            Assert.False(Bepc(vm).PagePrecedenteCommand.CanExecute(null));
            Assert.True(Bepc(vm).PageSuivanteCommand.CanExecute(null));

            Bepc(vm).PageSuivanteCommand.Execute(null);

            Assert.Equal(5, Bepc(vm).CandidatsAffiches.Count);
            Assert.True(Bepc(vm).PagePrecedenteCommand.CanExecute(null));
            Assert.False(Bepc(vm).PageSuivanteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ConfirmerExportAsync_affiche_un_message_de_succes_distinct()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            await Bepc(vm).ConfirmerExportAsync();

            Assert.Equal("Liste des candidats exportée et transmise.", Bepc(vm).MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Audit §59, point le plus critique : une DomainException levée
    /// par le service local (ex. candidat déjà traité par un autre poste)
    /// doit être catchée et affichée, jamais remonter non observée.</summary>
    [Fact]
    public async Task DefinirResultatAsync_catche_une_DomainException_avec_un_message_personnalise()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            var candidatId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Convoques));
            service.CandidatsParSession[sessionId] = [new(candidatId, IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            service.EchecProchainAppel = new GenieSoft.Domain.Exceptions.DomainException("Candidat introuvable.");

            var ligne = Bepc(vm).Candidats.Single(c => c.Id == candidatId);
            var ex = await Record.ExceptionAsync(() => vm.MarquerAdmisCommand.ExecuteAsync(ligne));

            Assert.Null(ex);
            Assert.Equal("Impossible d'enregistrer ce résultat : Candidat introuvable.", Bepc(vm).Erreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 12.1 de l'audit (retour en arrière).</summary>
    [Fact]
    public async Task AnnulerTransmissionAsync_fait_revenir_la_session_a_liste_constituee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Transmise));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Assert.True(Bepc(vm).PeutAnnulerTransmission);

            var tache = Bepc(vm).AnnulerTransmissionCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(EtapeSessionExamenApi.ListeConstituee, Bepc(vm).Session!.Etape);
            Assert.True(Bepc(vm).PeutExporter);
            Assert.False(Bepc(vm).PeutAnnulerTransmission);
            Assert.Equal("Transmission annulée.", Bepc(vm).MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 12.1 de l'audit (retour en arrière).</summary>
    [Fact]
    public async Task AnnulerConvocationAsync_fait_revenir_la_session_a_transmise()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Convoques));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Assert.True(Bepc(vm).PeutAnnulerConvocation);

            var tache = Bepc(vm).AnnulerConvocationCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(EtapeSessionExamenApi.Transmise, Bepc(vm).Session!.Etape);
            Assert.True(Bepc(vm).PeutConvoquer);
            Assert.False(Bepc(vm).PeutAnnulerConvocation);
            Assert.Equal("Convocation annulée.", Bepc(vm).MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 12.2 de l'audit (ajout de classe après création).</summary>
    [Fact]
    public async Task AjouterClasseAsync_ajoute_les_candidats_et_affiche_un_message()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [];
            var autreClasseId = Guid.NewGuid();
            service.CandidatsAAjouterParClasse[autreClasseId] = [new(Guid.NewGuid(), IdEleve2, autreClasseId, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Bepc(vm).ClasseAAjouter = new ClasseApiDto(autreClasseId, "3ème B", Guid.NewGuid(), null, IdAnnee, 38, CycleApi.College, TypeEnseignementApi.General, null);

            await Bepc(vm).AjouterClasseCommand.ExecuteAsync(null);

            Assert.Equal("1 candidat(s) ajouté(s) depuis « 3ème B ».", Bepc(vm).MessageConfirmation);
            Assert.Single(Bepc(vm).Candidats);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 12.2 de l'audit — une DomainException (ex. aucun élève
    /// actif dans la classe) doit être catchée et affichée, jamais remonter.</summary>
    [Fact]
    public async Task AjouterClasseAsync_catche_une_DomainException_avec_un_message_personnalise()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [];
            var classeVideId = Guid.NewGuid();

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Bepc(vm).ClasseAAjouter = new ClasseApiDto(classeVideId, "3ème C", Guid.NewGuid(), null, IdAnnee, 38, CycleApi.College, TypeEnseignementApi.General, null);

            await Bepc(vm).AjouterClasseCommand.ExecuteAsync(null);

            Assert.Equal("Impossible d'ajouter cette classe : Aucun nouvel élève actif trouvé dans cette classe.", Bepc(vm).Erreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 12.3 de l'audit (détection automatique des inscriptions).</summary>
    [Fact]
    public async Task ChargerAsync_expose_le_nombre_de_candidats_detectes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];
            service.CandidatsDetectesParSession[sessionId] = [new(Guid.NewGuid(), IdEleve2, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.Equal(1, Bepc(vm).NombreCandidatsDetectes);
            Assert.True(Bepc(vm).PeutAjouterCandidatsDetectes);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Point 12.3 de l'audit (détection automatique des inscriptions).</summary>
    [Fact]
    public async Task AjouterCandidatsDetectesAsync_ajoute_les_candidats_et_affiche_un_message()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsExamen);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];
            service.CandidatsDetectesParSession[sessionId] = [new(Guid.NewGuid(), IdEleve2, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            await Bepc(vm).AjouterCandidatsDetectesCommand.ExecuteAsync(null);

            Assert.Equal("1 nouveau(x) candidat(s) ajouté(s).", Bepc(vm).MessageConfirmation);
            Assert.Equal(2, Bepc(vm).Candidats.Count);
            Assert.Equal(0, Bepc(vm).NombreCandidatsDetectes);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Boutons d'écriture masqués sans le droit du service local (2026-10-30) : un compte qui consulte ne voit pas ce qu'il ne peut pas faire. Les actions du panneau exigent aussi le droit de leur étape.</summary>
    [Fact]
    public void Creer_une_session_est_masque_sans_le_droit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel(new FakeSessionExamenRepository()).Panneaux[0];
            Assert.False(vm.PeutCreerSession);

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.SessionExamenCreer]);
            vm = CreerViewModel(new FakeSessionExamenRepository()).Panneaux[0];
            Assert.True(vm.PeutCreerSession);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
