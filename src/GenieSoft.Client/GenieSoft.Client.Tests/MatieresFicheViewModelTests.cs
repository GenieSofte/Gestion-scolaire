using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// MatieresFicheView n'affichait jusqu'ici que des données figées pour
/// "Mathématiques" — la fiche charge désormais les vraies cartes
/// "Coefficients par niveau", "Enseignants assignés" et "Classes où la
/// matière est enseignée" depuis ContexteFicheMatiere + les repositories.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class MatieresFicheViewModelTests
{
    private static readonly Guid IdMaths = Guid.NewGuid();
    private static readonly Guid IdNiveauSixieme = Guid.NewGuid();
    private static readonly Guid IdAnneeEnCours = Guid.NewGuid();
    private static readonly Guid IdAnneePassee = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdClasseA = Guid.NewGuid();
    private static readonly Guid IdClasseB = Guid.NewGuid();

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([new MatiereApiDto(IdMaths, "Mathématiques", "MATH")]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => Task.CompletedTask;

        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => Task.CompletedTask;
    }

    private sealed class FakeCoefficientMatiereRepository : ICoefficientMatiereRepository
    {
        /// <summary>Simule le refus de ServiceCoefficientsMatiereLocal pour un
        /// doublon matière/niveau/année (2026-10-01, bug signalé par
        /// l'utilisateur) : DomainException, jamais AppelApiEchoueException.</summary>
        public bool DoitRefuserCommeDoublon { get; set; }

        public Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<CoefficientMatiereApiDto>>(
            [
                new CoefficientMatiereApiDto(Guid.NewGuid(), IdMaths, IdNiveauSixieme, IdAnneeEnCours, 4m),
            ]);

        public Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct)
        {
            if (DoitRefuserCommeDoublon)
                throw new GenieSoft.Domain.Exceptions.DomainException("Un coefficient existe déjà pour cette matière, ce niveau et cette année scolaire.");

            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>([new NiveauClasseApiDto(IdNiveauSixieme, "6ème", CycleApi.College)]);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(
            [
                new AnneeScolaireApiDto(IdAnneePassee, "2023-2024", DateTime.Today.AddYears(-2), DateTime.Today.AddYears(-1)),
                // Couvre la date du jour : doit être choisie par défaut par ChoisirAnneeParDefaut.
                new AnneeScolaireApiDto(IdAnneeEnCours, "Année en cours", DateTime.Today.AddMonths(-3), DateTime.Today.AddMonths(9)),
            ]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>(
            [
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant, IdClasseA, IdMaths, IdAnneeEnCours, null, null, ProfesseurPrincipal: true),
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant, IdClasseB, IdMaths, IdAnneeEnCours, null, null, ProfesseurPrincipal: false),
            ]);

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [
                new ClasseApiDto(IdClasseA, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), 2, CycleApi.College, TypeEnseignementApi.General, null),
                new ClasseApiDto(IdClasseB, "6ème B", Guid.NewGuid(), null, Guid.NewGuid(), 2, CycleApi.College, TypeEnseignementApi.General, null),
            ]);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
            [
                new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null),
            ]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static MatieresFicheViewModel CreerViewModel(MatiereLigne ligne, FakeCoefficientMatiereRepository? coefficients = null)
    {
        ContexteFicheMatiere.Prochain = ligne;
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new MatieresFicheViewModel(
            new FakeMatiereRepository(), coefficients ?? new FakeCoefficientMatiereRepository(), new FakeNiveauClasseRepository(),
            new FakeAnneeScolaireRepository(), new FakeAffectationRepository(), new FakeClasseRepository(), new FakeEnseignantRepository());
    }

    [Fact]
    public async Task ChargeLesCoefficientsLesEnseignantsEtLesClassesReels()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheMatiere.Prochain = null;
        try
        {
            var ligne = new MatiereLigne(IdMaths, "Mathématiques", "MATH", "Non configuré", "—", 0, 0);
            var vm = CreerViewModel(ligne);

            // Le contexte doit être consommé et remis à null par le constructeur.
            Assert.Null(ContexteFicheMatiere.Prochain);
            Assert.Equal("Mathématiques", vm.NomAffiche);

            // Laisse ChargerAsync (lancé en tâche de fond par le constructeur) se terminer.
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Single(vm.Coefficients);
            Assert.Equal("6ème", vm.Coefficients[0].NiveauNom);
            Assert.Equal("Année en cours", vm.Coefficients[0].AnneeLibelle);
            Assert.Equal("4", vm.Coefficients[0].CoefficientAffiche);

            Assert.Equal("Collège", vm.CyclesAffiche);
            Assert.Equal("4", vm.CoefficientAffiche);
            Assert.Equal(2, vm.NombreClasses);
            Assert.Equal(1, vm.NombreEnseignants);

            Assert.Single(vm.EnseignantsAssignes);
            Assert.Equal("Halima Issoufou", vm.EnseignantsAssignes[0].Nom);
            Assert.Equal("6ème A, 6ème B", vm.EnseignantsAssignes[0].ClassesAffiche);

            Assert.Equal(2, vm.ClassesEnseignees.Count);
            Assert.Contains("6ème A", vm.ClassesEnseignees);
            Assert.Contains("6ème B", vm.ClassesEnseignees);

            // L'année couvrant la date du jour est présélectionnée pour le
            // formulaire d'ajout inline, pas la plus ancienne de la liste.
            Assert.Equal(IdAnneeEnCours, vm.AnneeSelectionnee?.Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheMatiere.Prochain = null;
        }
    }

    /// <summary>Corrige un vrai plantage signalé par l'utilisateur (2026-10-01) :
    /// assigner le même coefficient (matière + niveau + année) une seconde
    /// fois faisait planter l'app au lieu d'afficher un message. Cause :
    /// ServiceCoefficientsMatiereLocal (implémentation locale SQLite) lève
    /// DomainException pour un doublon, jamais AppelApiEchoueException — le
    /// seul type que ce ViewModel savait attraper jusqu'ici. Vérifie que le
    /// message s'affiche proprement (ErreurCoefficient) sans que l'exception
    /// ne remonte plus loin, ET que le formulaire garde la saisie de
    /// l'utilisateur (CoefficientSaisi non réinitialisé) pour qu'il puisse
    /// corriger sans tout retaper.</summary>
    [Fact]
    public async Task AjouterCoefficientAsync_affiche_un_message_clair_sur_un_doublon_au_lieu_de_planter()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheMatiere.Prochain = null;
        try
        {
            var ligne = new MatiereLigne(IdMaths, "Mathématiques", "MATH", "Non configuré", "—", 0, 0);
            var coefficients = new FakeCoefficientMatiereRepository { DoitRefuserCommeDoublon = true };
            var vm = CreerViewModel(ligne, coefficients);
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            vm.NiveauSelectionne = vm.NiveauxDisponibles[0];
            vm.CoefficientSaisi = 4m;

            await vm.AjouterCoefficientCommand.ExecuteAsync(null);

            Assert.Equal("Un coefficient existe déjà pour cette matière, ce niveau et cette année scolaire.", vm.ErreurCoefficient);
            Assert.False(vm.EstEnCoursAjoutCoefficient);
            Assert.Equal(4m, vm.CoefficientSaisi);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheMatiere.Prochain = null;
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new MatieresFicheViewModel();

        Assert.NotNull(vm);
    }
}
