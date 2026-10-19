using System;
using System.Collections.Generic;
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
/// "Effectif maximum" arrondi et borné à [1, 500], "Professeur principal"
/// réellement assigné si une matière est aussi choisie, messages d'échec/
/// succès personnalisés. Aucun test n'existait pour ce ViewModel avant cette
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

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => throw new NotSupportedException();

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

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>([new NiveauClasseApiDto(IdNiveau, "6ème", CycleApi.College)]);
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
                [new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([new MatiereApiDto(IdMatiere, "Mathématiques", null)]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public List<CreerAffectationEnseignantApiRequest> Creations { get; } = [];

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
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

            Assert.Single(vm.NiveauxDisponibles);
            Assert.Single(vm.AnneesDisponibles);
            Assert.Single(vm.EnseignantsDisponibles);
            Assert.Single(vm.MatieresDisponibles);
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

    [Fact]
    public async Task MatiereDevientObligatoireSeulementSiUnProfesseurEstSelectionne()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            Assert.Null(vm.MatiereErreur);

            vm.ProfPrincipalSelectionne = vm.EnseignantsDisponibles[0];

            Assert.Equal("La matière est obligatoire pour assigner un titulaire.", vm.MatiereErreur);

            vm.MatiereSelectionnee = vm.MatieresDisponibles[0];

            Assert.Null(vm.MatiereErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task CreerEnvoieLaClasseEtAssigneLeTitulaireSiMatiereChoisie()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            var affectations = new FakeAffectationRepository();
            var vm = await CreerEtAttendreChargementAsync(classes, affectations);
            vm.Nom = "4ème C";
            vm.CycleIndex = 1;
            vm.NiveauSelectionne = vm.NiveauxDisponibles[0];
            vm.AnneeSelectionnee = vm.AnneesDisponibles[0];
            vm.EffectifMaximum = 30;
            vm.ProfPrincipalSelectionne = vm.EnseignantsDisponibles[0];
            vm.MatiereSelectionnee = vm.MatieresDisponibles[0];

            await vm.CreerCommand.ExecuteAsync(null);

            var requeteClasse = Assert.Single(classes.Creations);
            Assert.Equal("4ème C", requeteClasse.Nom);
            var requeteAffectation = Assert.Single(affectations.Creations);
            Assert.Equal(IdEnseignant, requeteAffectation.EnseignantId);
            Assert.Equal(IdMatiere, requeteAffectation.MatiereId);
            Assert.True(requeteAffectation.ProfesseurPrincipal);
            Assert.Equal("4ème C créée avec succès.", vm.StatutFormulaire);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task CreerNAssigneAucunTitulaireSiAucunProfesseurNestSelectionne()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var classes = new FakeClasseRepository();
            var affectations = new FakeAffectationRepository();
            var vm = await CreerEtAttendreChargementAsync(classes, affectations);
            vm.Nom = "4ème D";
            vm.CycleIndex = 1;
            vm.NiveauSelectionne = vm.NiveauxDisponibles[0];
            vm.AnneeSelectionnee = vm.AnneesDisponibles[0];
            vm.EffectifMaximum = 30;

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Single(classes.Creations);
            Assert.Empty(affectations.Creations);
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
