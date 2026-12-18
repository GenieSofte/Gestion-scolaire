using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ClassesNouveauViewModel après la revue "équipe pluridisciplinaire"
/// du 2026-10-04 (RAPPORT.md §44) : "Annuler"/fil d'Ariane réellement
/// navigables, validation vivante, bornes alignées sur CreerClasseValidator,
/// "Effectif maximum" arrondi et borné à [1, 500], messages d'échec/succès
/// personnalisés ; puis, au Point 7.2 de l'audit (2026-10-22), « Matières
/// enseignées » : plusieurs matières avec leur enseignant à la création, dont
/// un titulaire (drapeau sur l'une des affectations). Aucun test n'existait pour ce ViewModel avant cette
/// revue.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesNouveauViewModelTests
{
    private sealed class FakeClasseRepository : IClasseRepository
    {
        public List<CreerClasseApiRequest> Creations { get; } = [];
        public Guid IdARenvoyer { get; set; } = Guid.NewGuid();
        public Exception? ExceptionACreer { get; set; }

        public List<ClasseApiDto> Existantes { get; } = [];

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>(Existantes);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
        {
            if (ExceptionACreer is not null) throw ExceptionACreer;
            Creations.Add(requete);
            return Task.FromResult(IdARenvoyer);
        }

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static readonly Guid IdNiveau = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdMatiere = Guid.NewGuid();
    private static readonly Guid IdMatiereFrancais = Guid.NewGuid();

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>(
                [new NiveauClasseApiDto(IdNiveau, "6ème", CycleApi.College), new NiveauClasseApiDto(Guid.NewGuid(), "CM2", CycleApi.Primaire)]);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(
                [new AnneeScolaireApiDto(IdAnnee, "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30))]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
                [new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null, MatiereIds: [IdMatiere, IdMatiereFrancais])]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>(
                [new MatiereApiDto(IdMatiere, "Mathématiques", null), new MatiereApiDto(IdMatiereFrancais, "Français", null)]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public List<CreerAffectationEnseignantApiRequest> Creations { get; } = [];
        public Guid? MatiereEnEchec { get; set; }

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
            if (requete.MatiereId == MatiereEnEchec) throw new AppelApiEchoueException("Matière indisponible.");
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private static ClassesNouveauViewModel CreerViewModel(
        FakeClasseRepository? classes = null, FakeAffectationRepository? affectations = null) =>
        new(classes ?? new FakeClasseRepository(), new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(),
            new FakeEnseignantRepository(), new FakeMatiereRepository(), affectations ?? new FakeAffectationRepository());

    private static async Task<ClassesNouveauViewModel> CreerEtAttendreChargementAsync(
        FakeClasseRepository? classes = null, FakeAffectationRepository? affectations = null)
    {
        var vm = CreerViewModel(classes, affectations);
        for (var i = 0; i < 50 && vm.EstChargementReferences; i++) await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task ChargementInitialPeupleNiveauxAnneesEnseignantsEtMatieres()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();

            Assert.Empty(vm.NiveauxDisponibles); // rien tant que le cycle n'est pas choisi
            vm.CycleIndex = 1;
            Assert.Equal("6ème", Assert.Single(vm.NiveauxDisponibles).Nom);
            Assert.Single(vm.AnneesDisponibles);
            Assert.Equal(["Français", "Mathématiques"], vm.Matieres.Lignes.Select(l => l.Matiere.Nom));
            Assert.All(vm.Matieres.Lignes, l => Assert.Single(l.Enseignants));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task SeulsLesNiveauxDuCycleChoisiSontProposes()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            Assert.Equal("Choisissez d'abord le cycle", vm.TexteChoixNiveau);

            vm.CycleIndex = 1; // Collège
            vm.NiveauSelectionne = vm.NiveauxDisponibles.Single();
            Assert.Equal("Sélectionner…", vm.TexteChoixNiveau);

            vm.CycleIndex = 0; // Primaire : la « 6ème » du collège n'y est ni proposée ni gardée
            Assert.Equal(["CM2"], vm.NiveauxDisponibles.Select(n => n.Nom));
            Assert.Null(vm.NiveauSelectionne);

            vm.CycleIndex = 3; // Jardin d'enfants : aucun niveau créé
            Assert.Empty(vm.NiveauxDisponibles);
            Assert.Equal("Aucun niveau dans ce cycle (Paramètres › Niveaux et filières)", vm.TexteChoixNiveau);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task LaValidationEstVivanteDesLaFrappe()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();

            vm.Nom = "A";
            vm.Nom = "";
            Assert.Equal("Le nom de la classe est obligatoire.", vm.NomErreur);

            vm.Nom = "4ème C";
            Assert.Null(vm.NomErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task NomRefuseAuDelaDe100Caracteres()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            vm.Nom = new string('A', 101);
            Assert.Equal("Le nom de la classe ne doit pas dépasser 100 caractères.", vm.NomErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task EffectifMaximumEstArrondiALEntierDesLaSaisie()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            vm.EffectifMaximum = 29.6m;
            Assert.Equal(30m, vm.EffectifMaximum);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task EffectifMaximumRefuseAuDelaDe500()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            vm.EffectifMaximum = 501;
            Assert.Equal("L'effectif maximum doit être compris entre 1 et 500.", vm.EffectifMaximumErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    private static async Task<ClassesNouveauViewModel> CreerFormulaireValideAsync(
        FakeClasseRepository? classes = null, FakeAffectationRepository? affectations = null)
    {
        var vm = await CreerEtAttendreChargementAsync(classes, affectations);
        vm.Nom = "4ème C";
        vm.CycleIndex = 1;
        vm.NiveauSelectionne = vm.NiveauxDisponibles[0];
        vm.AnneeSelectionnee = vm.AnneesDisponibles[0];
        vm.EffectifMaximum = 30;
        return vm;
    }

    private static void Cocher(ClassesNouveauViewModel vm, Guid matiereId, bool avecEnseignant = true)
    {
        var ligne = vm.Matieres.Lignes.Single(l => l.Matiere.Id == matiereId);
        ligne.EstCochee = true;
        ligne.Enseignant = avecEnseignant ? ligne.Enseignants[0] : null; // seul enseignant de la matière : présélectionné
    }

    [Fact]
    public async Task UneMatiereCocheeSansEnseignantBloqueLaCreationEtSeSignaleSurSaLigne()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            var vm = await CreerFormulaireValideAsync(classes);
            Cocher(vm, IdMatiere, avecEnseignant: false);

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Empty(classes.Creations);
            Assert.Equal("Corrigez les champs en rouge avant d’enregistrer", vm.StatutFormulaire);
            Assert.Equal("Choisissez l'enseignant de cette matière.", vm.Matieres.Lignes.Single(l => l.Matiere.Id == IdMatiere).Erreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task CreerEnvoieLaClasseEtUneAffectationParMatiereCocheeDontLeTitulaire()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            var affectations = new FakeAffectationRepository();
            var vm = await CreerFormulaireValideAsync(classes, affectations);
            Cocher(vm, IdMatiere);
            Cocher(vm, IdMatiereFrancais);
            vm.Matieres.Titulaire = vm.Matieres.Lignes.Single(l => l.Matiere.Id == IdMatiere);

            await vm.CreerCommand.ExecuteAsync(null);

            var requeteClasse = Assert.Single(classes.Creations);
            Assert.Equal("4ème C", requeteClasse.Nom);
            Assert.Equal(2, affectations.Creations.Count);
            Assert.All(affectations.Creations, a => Assert.Equal(classes.IdARenvoyer, a.ClasseId));
            Assert.All(affectations.Creations, a => Assert.Equal(IdAnnee, a.AnneeScolaireId));
            Assert.All(affectations.Creations, a => Assert.Equal(IdEnseignant, a.EnseignantId));
            Assert.True(affectations.Creations.Single(a => a.MatiereId == IdMatiere).ProfesseurPrincipal);
            Assert.False(affectations.Creations.Single(a => a.MatiereId == IdMatiereFrancais).ProfesseurPrincipal);
            Assert.Equal("4ème C créée avec succès, avec 2 matières.", vm.StatutFormulaire);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task CreerNAffecteAucuneMatiereSiRienNEstCoche()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            var affectations = new FakeAffectationRepository();
            var vm = await CreerFormulaireValideAsync(classes, affectations);

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Single(classes.Creations);
            Assert.Empty(affectations.Creations);
            Assert.Equal("4ème C créée avec succès.", vm.StatutFormulaire);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task UneMatiereEnEchecApresLaCreationDeLaClasseEstAnnonceeSansDireQueLaClasseEstEnEchec()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            var affectations = new FakeAffectationRepository { MatiereEnEchec = IdMatiereFrancais };
            var vm = await CreerFormulaireValideAsync(classes, affectations);
            Cocher(vm, IdMatiere);
            Cocher(vm, IdMatiereFrancais);

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Single(classes.Creations);
            Assert.Equal(IdMatiere, Assert.Single(affectations.Creations).MatiereId);
            Assert.Equal(
                "4ème C a été créée, mais certaines matières n'ont pas pu être affectées : Français : Matière indisponible. Ouvrez « Modifier » pour les compléter.",
                vm.StatutFormulaire);
            // La classe existe : le formulaire repart vide pour ne pas la créer une seconde fois.
            Assert.Equal(string.Empty, vm.Nom);
            Assert.All(vm.Matieres.Lignes, l => Assert.False(l.EstCochee));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    private static ClasseApiDto ClasseExistante(string nom, Guid anneeId, bool archivee = false) =>
        new(Guid.NewGuid(), nom, IdNiveau, null, anneeId, 30, CycleApi.College, TypeEnseignementApi.General, null, archivee);

    [Fact]
    public async Task UnNomDejaPrisDansLAnneeEstSignaleSousToutesSesEcrituresEtBloqueLaCreation()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            classes.Existantes.Add(ClasseExistante("4ème C", IdAnnee));
            var vm = await CreerFormulaireValideAsync(classes); // le nom est saisi avant l'année : le choix de l'année revérifie

            Assert.Equal("Une classe « 4ème C » existe déjà dans cette année scolaire : deux classes ne peuvent pas porter le même nom.", vm.NomErreur);
            vm.Nom = "4e C";
            Assert.Equal("Une classe « 4ème C » existe déjà dans cette année scolaire : « 4e C » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.", vm.NomErreur);

            await vm.CreerCommand.ExecuteAsync(null);
            Assert.Empty(classes.Creations);

            vm.Nom = "4ème D";
            Assert.Null(vm.NomErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task UneClasseArchiveeOuDUneAutreAnneeNeBloquePasLeNomMaisLaClasseQuOnVientDeCreerLeBloque()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            classes.Existantes.Add(ClasseExistante("4ème C", Guid.NewGuid()));
            classes.Existantes.Add(ClasseExistante("4ème C", IdAnnee, archivee: true));
            var vm = await CreerFormulaireValideAsync(classes);
            Assert.Null(vm.NomErreur);

            await vm.CreerCommand.ExecuteAsync(null);
            Assert.Single(classes.Creations);

            vm.Nom = "4e C";
            vm.AnneeSelectionnee = vm.AnneesDisponibles[0];
            Assert.Equal("Une classe « 4ème C » existe déjà dans cette année scolaire : « 4e C » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.", vm.NomErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task EchecDeLaCreationEstContextualise()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository { ExceptionACreer = new AppelApiEchoueException("Erreur serveur.") };
            var vm = await CreerEtAttendreChargementAsync(classes);
            vm.Nom = "4ème C";
            vm.CycleIndex = 1;
            vm.NiveauSelectionne = vm.NiveauxDisponibles[0];
            vm.AnneeSelectionnee = vm.AnneesDisponibles[0];
            vm.EffectifMaximum = 30;

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Equal("Impossible de créer la classe : Erreur serveur.", vm.StatutFormulaire);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task AnnulerEtRetournerVersListeDemandentLaNavigationVersLaListe()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            string? routeDemandee = null;
            vm.NavigationDemandee += (_, route) => routeDemandee = route;

            vm.AnnulerCommand.Execute(null);
            Assert.Equal("classes", routeDemandee);

            routeDemandee = null;
            vm.RetournerVersListe();
            Assert.Equal("classes", routeDemandee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
