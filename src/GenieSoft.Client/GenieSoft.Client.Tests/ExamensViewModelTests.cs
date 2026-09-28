using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Examens;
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
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>([Eleve1, Eleve2]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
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
    }

    private static ExamensViewModel CreerViewModel(FakeSessionExamenRepository service)
        => new(new FakeAnneeScolaireRepository(), new FakeClasseRepository(), new FakeEleveRepository(), service);

    private static async Task AttendreChargementAsync(ExamensViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Sans_session_les_deux_panneaux_proposent_den_creer_une()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel(new FakeSessionExamenRepository());
            await AttendreChargementAsync(vm);

            Assert.Null(vm.PanneauBepc.Session);
            Assert.Null(vm.PanneauBac.Session);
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
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.Transmise));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.NotNull(vm.PanneauBepc.Session);
            Assert.Single(vm.PanneauBepc.Candidats);
            Assert.Equal("Rakia Halidou", vm.PanneauBepc.Candidats[0].Nom);
            Assert.True(vm.PanneauBepc.Etape2Courant);
            Assert.True(vm.PanneauBepc.PeutConvoquer);
            Assert.False(vm.PanneauBepc.PeutExporter);
            Assert.Null(vm.PanneauBac.Session);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task MarquerAdmis_enregistre_le_resultat_et_fait_passer_la_session_a_resultats_recus_une_fois_tous_traites()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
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
            Assert.True(vm.PanneauBepc.PeutEnregistrerResultat);

            var ligne1 = vm.PanneauBepc.Candidats.Single(c => c.Id == candidat1Id);
            await vm.MarquerAdmisCommand.ExecuteAsync(ligne1);

            Assert.True(vm.PanneauBepc.Etape3Courant, "un seul candidat traité : la session doit rester à l'étape Convoqués");

            var ligne2 = vm.PanneauBepc.Candidats.Single(c => c.Id == candidat2Id);
            await vm.MarquerAjourneCommand.ExecuteAsync(ligne2);

            Assert.True(vm.PanneauBepc.Etape4Fait, "les deux candidats sont traités : la session doit passer à Résultats reçus");
            Assert.True(vm.PanneauBepc.Candidats.Single(c => c.Id == candidat1Id).EstAdmis);
            Assert.True(vm.PanneauBepc.Candidats.Single(c => c.Id == candidat2Id).EstAjourne);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task MarquerAdmis_resout_le_bon_panneau_quand_bepc_et_bac_ont_chacun_une_session()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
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

            var ligneBac = vm.PanneauBac.Candidats.Single(c => c.Id == candidatBacId);
            await vm.MarquerAdmisCommand.ExecuteAsync(ligneBac);

            Assert.True(vm.PanneauBac.Candidats.Single(c => c.Id == candidatBacId).EstAdmis);
            Assert.True(vm.PanneauBepc.Candidats[0].Resultat == ResultatExamenApi.EnAttente, "le panneau BEPC ne doit pas être affecté");
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ConstruireExportCsv_liste_les_candidats_du_panneau()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [new(Guid.NewGuid(), IdEleve1, IdClasse3A, ResultatExamenApi.EnAttente)];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);

            var (nomFichier, contenu) = vm.PanneauBepc.ConstruireExportCsv();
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
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeSessionExamenRepository();
            var sessionId = Guid.NewGuid();
            service.Sessions.Add(new SessionExamenApiDto(sessionId, TypeExamenApi.Bepc, IdAnnee, EtapeSessionExamenApi.ListeConstituee));
            service.CandidatsParSession[sessionId] = [];

            var vm = CreerViewModel(service);
            await AttendreChargementAsync(vm);
            Assert.True(vm.PanneauBepc.PeutExporter);

            await vm.PanneauBepc.ConfirmerExportAsync();

            Assert.True(vm.PanneauBepc.Etape2Courant);
            Assert.True(vm.PanneauBepc.PeutConvoquer);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task VoirStatistiques_demande_la_navigation_vers_lecran_statistiques()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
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
}
