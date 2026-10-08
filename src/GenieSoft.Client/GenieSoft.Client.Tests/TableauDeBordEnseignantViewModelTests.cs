using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class TableauDeBordEnseignantViewModelTests
{
    private static readonly Guid EnseignantId = Guid.NewGuid();
    private static readonly Guid AnneeScolaireId = Guid.NewGuid();
    private static readonly Guid ClasseAId = Guid.NewGuid();
    private static readonly Guid ClasseBId = Guid.NewGuid();
    private static readonly Guid MatiereId = Guid.NewGuid();

    private sealed class FausseAffectations(IReadOnlyList<AffectationEnseignantApiDto> valeurs) : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    /// <summary>Simule une panne réseau réelle (pas juste un code Http
    /// d'échec) sur ObtenirAffectationsEnseignantsAsync — utilisée pour
    /// prouver que EvaluationsEnBrouillonCount (seule source hors-ligne de cet
    /// écran) reste calculé indépendamment (I2).</summary>
    private sealed class AffectationsEnPanneReseau : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) =>
            throw new System.Net.Http.HttpRequestException("Panne réseau simulée");
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesClasses(IReadOnlyList<ClasseApiDto> valeurs) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesInscriptions(IReadOnlyList<InscriptionApiDto> valeurs) : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxCreneaux(IReadOnlyList<CreneauEdtApiDto> valeurs) : ICreneauEdtRepository
    {
        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesEvaluations(IReadOnlyList<EvaluationApiDto> valeurs) : IEvaluationRepository
    {
        public Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
        public Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesPresences(IReadOnlyList<PresenceApiDto> valeurs) : IPresenceRepository
    {
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult(valeurs);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxEtablissement : IEtablissementRepository
    {
        public bool LeveUneErreur { get; set; }
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "École Test", SecteurApi.Prive, null, null, null, null,
            null, null, null, null, 10m, 5, 60, false, false);

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
            => LeveUneErreur ? throw new AppelApiEchoueException("Serveur indisponible.") : Task.FromResult(Etablissement);
        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesAnneesScolaires : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Annees { get; set; } = [new(AnneeScolaireId, "2026-2027", DateTime.UtcNow.AddMonths(-3), DateTime.UtcNow.AddMonths(9))];
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Annees);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotImplementedException();
    }

    private static TableauDeBordEnseignantViewModel CreerViewModel(
        IReadOnlyList<AffectationEnseignantApiDto> affectations, IReadOnlyList<ClasseApiDto> classes,
        IReadOnlyList<InscriptionApiDto> inscriptions, IReadOnlyList<CreneauEdtApiDto>? creneaux = null,
        IReadOnlyList<EvaluationApiDto>? evaluations = null, IReadOnlyList<PresenceApiDto>? presences = null,
        IEtablissementRepository? etablissement = null)
    {
        ContexteTableauDeBordEnseignant.Prochain = new EnseignantLigne(EnseignantId, "Zeinabou", "Moussa", Guid.NewGuid(), true);
        return new TableauDeBordEnseignantViewModel(
            new FausseAffectations(affectations), new FaussesClasses(classes), new FaussesInscriptions(inscriptions),
            new FauxCreneaux(creneaux ?? []), new FaussesEvaluations(evaluations ?? []), new FaussesPresences(presences ?? []),
            etablissement ?? new FauxEtablissement(), new FaussesAnneesScolaires());
    }

    private static async Task AttendreChargementAsync(TableauDeBordEnseignantViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task ConsommeLeContexteEtChargeSesClassesEtSonEffectif()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var affectations = new[]
            {
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true),
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseBId, MatiereId, AnneeScolaireId, null, null, false),
                new AffectationEnseignantApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, AnneeScolaireId, null, null, false),
                // Affectation orpheline (classe n'existe pas dans classes) — doit être filtrée
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, Guid.NewGuid(), MatiereId, AnneeScolaireId, null, null, false),
            };
            var classes = new[]
            {
                new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
                new ClasseApiDto(ClasseBId, "2nde A", Guid.NewGuid(), null, AnneeScolaireId, 35, CycleApi.Lycee, TypeEnseignementApi.General, "Salle 9"),
            };
            var inscriptions = new List<InscriptionApiDto>();
            for (var i = 0; i < 40; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseAId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive));
            for (var i = 0; i < 35; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseBId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive));

            var vm = CreerViewModel(affectations, classes, inscriptions);
            await AttendreChargementAsync(vm);

            Assert.Null(ContexteTableauDeBordEnseignant.Prochain);
            Assert.Equal("Zeinabou Moussa", vm.NomAffiche);
            Assert.Equal(2, vm.MesClasses.Count);
            Assert.Contains(vm.MesClasses, c => c.Nom == "3ème A" && c.Salle == "Salle 7" && c.EffectifEleves == 40 && c.ProfesseurPrincipal);
            Assert.Contains(vm.MesClasses, c => c.Nom == "2nde A" && c.EffectifEleves == 35 && !c.ProfesseurPrincipal);
            Assert.Equal(75, vm.ElevesSuivisTotal);
            // TDD coverage for formatting logic
            Assert.Equal("3ème A · 2nde A", vm.ClassesResumeAffiche);
            Assert.Equal("40 en 3ème A · 35 en 2nde A", vm.ElevesSuivisDetailAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task RetombeSurUnLibelleNeutreSiAucunContexte()
    {
        // Pas de SessionUtilisateur.Ouvrir ici : le court-circuit `||` sur
        // _enseignantId == Guid.Empty dans ChargerAsync empêche EstConnecte
        // d'être évalué — une session ouverte n'est jamais nécessaire pour ce cas.
        ContexteTableauDeBordEnseignant.Prochain = null;

        var vm = new TableauDeBordEnseignantViewModel(
            new FausseAffectations([]), new FaussesClasses([]), new FaussesInscriptions([]),
            new FauxCreneaux([]), new FaussesEvaluations([]), new FaussesPresences([]),
            new FauxEtablissement(), new FaussesAnneesScolaires());
        await AttendreChargementAsync(vm);

        // Audit équipe pluridisciplinaire (RAPPORT.md) : repli neutre
        // ("Enseignant"), jamais une identité fictive précise ("Zeinabou
        // Moussa") affichée pour un enseignant qui n'est pas réellement
        // celui consulté.
        Assert.Equal("Enseignant", vm.NomAffiche);
        Assert.Empty(vm.MesClasses);
        Assert.Equal(0, vm.ElevesSuivisTotal);
        // TDD coverage for formatting logic with empty collection
        Assert.Equal("—", vm.ClassesResumeAffiche);
        Assert.Equal("—", vm.ElevesSuivisDetailAffiche);
    }

    [Fact]
    public async Task VoirFicheEnseignantPoseLeContexteFicheEtDemandeLaNavigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var ligneOrigine = new EnseignantLigne(EnseignantId, "Zeinabou", "Moussa", Guid.NewGuid(), true,
                telephone: "90000000", qualification: "Licence", specialite: "Mathématiques");
            ContexteTableauDeBordEnseignant.Prochain = ligneOrigine;
            var vm = new TableauDeBordEnseignantViewModel(
                new FausseAffectations([]), new FaussesClasses([]), new FaussesInscriptions([]),
                new FauxCreneaux([]), new FaussesEvaluations([]), new FaussesPresences([]),
                new FauxEtablissement(), new FaussesAnneesScolaires());
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirFicheEnseignantCommand.Execute(null);

            // Même référence transmise, jamais reconstruite (C2) : preuve
            // qu'aucun champ (Sexe/Telephone/Qualification/Specialite/
            // StatutEnseignantId/Actif) n'est perdu au retour vers la Fiche.
            Assert.Same(ligneOrigine, ContexteFicheEnseignant.Prochain);
            Assert.Equal("enseignants-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheEnseignant.Prochain = null;
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task VoirSemaineCompletePoseLeContexteEdtEtDemandeLaNavigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirSemaineCompleteCommand.Execute(null);

            Assert.NotNull(ContexteEmploiDuTempsEnseignant.Prochain);
            Assert.Equal(EnseignantId, ContexteEmploiDuTempsEnseignant.Prochain!.Value.EnseignantId);
            Assert.Equal("enseignants-emploi-du-temps", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteEmploiDuTempsEnseignant.Prochain = null;
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task ChargeLesCreneauxDAujourdhuiTriesParHeure()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var jourSemaine = System.DateTime.Now.DayOfWeek == System.DayOfWeek.Sunday ? 7 : (int)System.DateTime.Now.DayOfWeek;
            var affectations = new[] { new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true) };
            var classes = new[] { new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var jourSemaineDifferent = jourSemaine == 7 ? 1 : jourSemaine + 1;
            var creneaux = new[]
            {
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, AnneeScolaireId, jourSemaine, new System.TimeSpan(10, 0, 0), new System.TimeSpan(11, 0, 0), "Salle 9"),
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, AnneeScolaireId, jourSemaine, new System.TimeSpan(8, 30, 0), new System.TimeSpan(9, 30, 0), "Salle 7"),
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, Guid.NewGuid(), AnneeScolaireId, jourSemaine, new System.TimeSpan(9, 0, 0), new System.TimeSpan(10, 0, 0), "Salle 3"),
                // Créneau du même enseignant mais jour différent — doit être filtré
                new CreneauEdtApiDto(Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, AnneeScolaireId, jourSemaineDifferent, new System.TimeSpan(14, 0, 0), new System.TimeSpan(15, 0, 0), "Salle 8"),
                // Créneau d'aujourd'hui, même enseignant, classe orpheline — doit être filtré
                new CreneauEdtApiDto(Guid.NewGuid(), Guid.NewGuid(), MatiereId, EnseignantId, AnneeScolaireId, jourSemaine, new System.TimeSpan(13, 0, 0), new System.TimeSpan(14, 0, 0), "Salle 10"),
            };

            var vm = CreerViewModel(affectations, classes, [], creneaux);
            await AttendreChargementAsync(vm);

            Assert.Equal(2, vm.CoursAujourdhuiCount);
            Assert.Equal(2, vm.CreneauxAujourdhui.Count);
            Assert.Equal("08h30 – 09h30", vm.CreneauxAujourdhui[0].HeureAffichee);
            Assert.Equal("3ème A", vm.CreneauxAujourdhui[0].Classe);
            Assert.Equal("Salle 7", vm.CreneauxAujourdhui[0].Salle);
            Assert.Equal("10h00 – 11h00", vm.CreneauxAujourdhui[1].HeureAffichee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task CompteLesEvaluationsEnBrouillonDeCetEnseignant()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var evaluations = new[]
            {
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 1, StatutEvaluationApi.Brouillon),
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, Guid.NewGuid(), "Devoir 2", DateTime.Today, 20, 1, StatutEvaluationApi.Validee),
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, Guid.NewGuid(), Guid.NewGuid(), "Devoir 3", DateTime.Today, 20, 1, StatutEvaluationApi.Brouillon),
            };

            var vm = CreerViewModel([], [], [], [], evaluations);
            await AttendreChargementAsync(vm);

            Assert.Equal(1, vm.EvaluationsEnBrouillonCount);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task RegroupeLesAffectationsDupliqueesPourLaMemeClasse()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var affectations = new[]
            {
                // Deux affectations pour LA MÊME classe (ex. professeur
                // principal + 2e matière) — la fausse ProfesseurPrincipal en
                // premier prouve que le résultat vient bien d'un OU logique
                // sur le groupe, pas juste du premier élément rencontré.
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, false),
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, Guid.NewGuid(), AnneeScolaireId, null, null, true),
            };
            var classes = new[]
            {
                new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
            };
            var inscriptions = new List<InscriptionApiDto>();
            for (var i = 0; i < 40; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseAId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive));

            var vm = CreerViewModel(affectations, classes, inscriptions);
            await AttendreChargementAsync(vm);

            var classe = Assert.Single(vm.MesClasses);
            Assert.Equal(40, vm.ElevesSuivisTotal);
            Assert.True(classe.ProfesseurPrincipal);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task NeCompteQueLesInscriptionsDeLAnneeScolaireDeLAffectation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var autreAnneeScolaireId = Guid.NewGuid();
            var affectations = new[]
            {
                new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true),
            };
            var classes = new[]
            {
                new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7"),
            };
            var inscriptions = new List<InscriptionApiDto>();
            for (var i = 0; i < 40; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseAId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive));
            // Même classe, mais une AUTRE année scolaire : ne doit PAS être
            // compté dans l'effectif de l'affectation courante (mutation-style
            // : retirer le filtre AnneeScolaireId ferait passer ce test à 65).
            for (var i = 0; i < 25; i++) inscriptions.Add(new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), autreAnneeScolaireId, ClasseAId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive));

            var vm = CreerViewModel(affectations, classes, inscriptions);
            await AttendreChargementAsync(vm);

            var classe = Assert.Single(vm.MesClasses);
            Assert.Equal(40, classe.EffectifEleves);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task ChargeLesEvaluationsIndependammentDUnePanneReseauSurLesAutresSources()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            ContexteTableauDeBordEnseignant.Prochain = new EnseignantLigne(EnseignantId, "Zeinabou", "Moussa", Guid.NewGuid(), true);
            var evaluations = new[]
            {
                new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, MatiereId, EnseignantId, Guid.NewGuid(), "Devoir 1", DateTime.Today, 20, 1, StatutEvaluationApi.Brouillon),
            };

            // ObtenirAffectationsEnseignantsAsync lève une HttpRequestException
            // (panne réseau réelle, pas juste un code d'échec Api) : les 3
            // sources HTTP (Affectations/Classes/Créneaux/Inscriptions) sont
            // donc indisponibles, mais les évaluations (source hors-ligne)
            // doivent rester correctement calculées.
            var vm = new TableauDeBordEnseignantViewModel(
                new AffectationsEnPanneReseau(), new FaussesClasses([]), new FaussesInscriptions([]),
                new FauxCreneaux([]), new FaussesEvaluations(evaluations), new FaussesPresences([]),
                new FauxEtablissement(), new FaussesAnneesScolaires());
            await AttendreChargementAsync(vm);

            Assert.Equal(1, vm.EvaluationsEnBrouillonCount);
            Assert.Empty(vm.MesClasses);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Theory]
    [InlineData(0, "0 élèves")]
    [InlineData(1, "1 élève")]
    [InlineData(2, "2 élèves")]
    [InlineData(40, "40 élèves")]
    public void EffectifAfficheAccordeLePluriel(int effectif, string attendu)
    {
        var classe = new ClasseEnseignantLigne(Guid.NewGuid(), "3ème A", "Salle 7", effectif, false);
        Assert.Equal(attendu, classe.EffectifAffiche);
    }

    [Fact]
    public void SalleAfficheeEstVideSiSalleEstNulleOuVide()
    {
        Assert.Equal("", new ClasseEnseignantLigne(Guid.NewGuid(), "3ème A", null, 10, false).SalleAffichee);
        Assert.Equal("", new ClasseEnseignantLigne(Guid.NewGuid(), "3ème A", "", 10, false).SalleAffichee);
    }

    [Fact]
    public void SalleAfficheeAjouteLeSeparateurSiSalleEstRenseignee()
    {
        var classe = new ClasseEnseignantLigne(Guid.NewGuid(), "3ème A", "Salle 7", 10, false);
        Assert.Equal(" · Salle 7", classe.SalleAffichee);
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new TableauDeBordEnseignantViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Audit équipe pluridisciplinaire (RAPPORT.md) : l'eyebrow du
    /// PageHeader était un littéral XAML figé.</summary>
    [Fact]
    public async Task EtablissementEtAnnee_reflete_letablissement_et_lannee_active_reels()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);

            Assert.Equal("École Test · Année 2026-2027", vm.EtablissementEtAnneeAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public void JourAujourdhuiAffiche_commence_par_Aujourdhui()
    {
        ContexteTableauDeBordEnseignant.Prochain = new EnseignantLigne(EnseignantId, "Zeinabou", "Moussa", Guid.NewGuid(), true);
        try
        {
            var vm = new TableauDeBordEnseignantViewModel(
                new FausseAffectations([]), new FaussesClasses([]), new FaussesInscriptions([]),
                new FauxCreneaux([]), new FaussesEvaluations([]), new FaussesPresences([]),
                new FauxEtablissement(), new FaussesAnneesScolaires());

            // Jusqu'ici un littéral XAML ("Aujourd'hui · lundi") affiché quel
            // que soit le jour réel — on vérifie seulement le préfixe ici
            // (le jour exact dépend de la date du run), le calcul du bon nom
            // de jour appartient à DateTime.ToString, pas à ce ViewModel.
            Assert.StartsWith("Aujourd'hui · ", vm.JourAujourdhuiAffiche);
        }
        finally
        {
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    /// <summary>Audit équipe pluridisciplinaire (RAPPORT.md) : la carte
    /// "Absences à traiter" affichait "3"/"3ème A · en attente de
    /// justification" quelle que soit la réalité — désormais calculée depuis
    /// les présences réelles, filtrées sur les classes de CET enseignant
    /// uniquement.</summary>
    [Fact]
    public async Task AbsencesATraiter_ne_compte_que_les_classes_de_cet_enseignant()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var affectations = new[] { new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true) };
            var classes = new[] { new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseAId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };
            var autreClasseId = Guid.NewGuid();
            var presences = new[]
            {
                new PresenceApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, DateTime.UtcNow.Date, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
                // Classe d'un AUTRE enseignant — ne doit jamais compter ici.
                new PresenceApiDto(Guid.NewGuid(), Guid.NewGuid(), autreClasseId, DateTime.UtcNow.Date, StatutPresenceApi.Absent, null, StatutJustificationApi.EnAttente, null),
                // Déjà justifiée — ne doit pas compter.
                new PresenceApiDto(Guid.NewGuid(), Guid.NewGuid(), ClasseAId, DateTime.UtcNow.Date, StatutPresenceApi.Absent, null, StatutJustificationApi.Justifiee, null),
            };

            var vm = CreerViewModel(affectations, classes, inscriptions, presences: presences);
            await AttendreChargementAsync(vm);

            Assert.Equal(1, vm.NombreAbsencesATraiter);
            Assert.Contains("3ème A", vm.PhraseAttentionAbsences);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task VoirClasse_pose_un_ClasseCarte_fidele_et_demande_la_navigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var affectations = new[] { new AffectationEnseignantApiDto(Guid.NewGuid(), EnseignantId, ClasseAId, MatiereId, AnneeScolaireId, null, null, true) };
            var classes = new[] { new ClasseApiDto(ClasseAId, "3ème A", Guid.NewGuid(), null, AnneeScolaireId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 7") };
            var inscriptions = new[] { new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), AnneeScolaireId, ClasseAId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive) };

            var vm = CreerViewModel(affectations, classes, inscriptions);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirClasseCommand.Execute(ClasseAId);

            Assert.Equal("classes-fiche", ecranDemande);
            Assert.NotNull(ContexteFicheClasse.Prochain);
            Assert.Equal(ClasseAId, ContexteFicheClasse.Prochain!.Id);
            Assert.Equal("3ème A", ContexteFicheClasse.Prochain!.Nom);
            Assert.Equal(1, ContexteFicheClasse.Prochain!.EffectifActuel);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
            ContexteFicheClasse.Prochain = null;
        }
    }

    [Fact]
    public async Task VoirClasse_ignore_un_identifiant_inconnu()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirClasseCommand.Execute(Guid.NewGuid());

            Assert.Null(ecranDemande);
            Assert.Null(ContexteFicheClasse.Prochain);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task AllerVersPresences_demande_la_navigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.AllerVersPresencesCommand.Execute(null);

            Assert.Equal("presences", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task AllerVersNotes_demande_la_navigation()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel([], [], []);
            await AttendreChargementAsync(vm);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.AllerVersNotesCommand.Execute(null);

            Assert.Equal("notes", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [Fact]
    public async Task Une_erreur_de_chargement_affiche_un_message_humain_plutot_que_rien()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel([], [], [], etablissement: new FauxEtablissement { LeveUneErreur = true });
            await AttendreChargementAsync(vm);

            Assert.Equal("—", vm.EtablissementEtAnneeAffiche);
            Assert.Equal("Serveur indisponible.", vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }
}
