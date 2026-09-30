using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Coverage ajoutée le 2026-09-28 en préalable à la migration DI du pilote
/// (docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md) :
/// aucun test n'existait sur ce ViewModel avant ce chantier.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EmploiDuTempsViewModelTests
{
    private sealed class FakeCreneauEdtRepository(IReadOnlyList<CreneauEdtApiDto> creneaux) : ICreneauEdtRepository
    {
        public FakeCreneauEdtRepository() : this([]) { }
        public bool ObtenirCreneauxAppele { get; private set; }

        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
        {
            ObtenirCreneauxAppele = true;
            return Task.FromResult(creneaux);
        }

        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository(IReadOnlyList<ClasseApiDto> classes) : IClasseRepository
    {
        public FakeClasseRepository() : this([]) { }
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(classes);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Constructeur_DI_testable_charge_les_creneaux_via_le_repository_injecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var creneaux = new FakeCreneauEdtRepository();
            var vm = new EmploiDuTempsViewModel(creneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(), new FakeClasseRepository(), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && !creneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);

            Assert.True(creneaux.ObtenirCreneauxAppele);
            Assert.Null(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task LaGrilleCommenceA8hEtNonA7hQuandTousLesCreneauxYTiennent()
    {
        // Reproduit le bug réel (2026-09-30) : un créneau créé à 8h-9h faisait
        // quand même apparaître une heure creuse à 7h en haut de la grille,
        // un plancher figé en dur jamais resserré à la plage réellement utilisée.
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test Utilisateur", []);
        try
        {
            var classeId = Guid.NewGuid();
            var classes = new List<ClasseApiDto>
            {
                new(classeId, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null),
            };
            var creneaux = new List<CreneauEdtApiDto>
            {
                new(Guid.NewGuid(), classeId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                    1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            };
            var repositoryCreneaux = new FakeCreneauEdtRepository(creneaux);

            var vm = new EmploiDuTempsViewModel(
                repositoryCreneaux, new FakeMatiereRepository(), new FakeEnseignantRepository(),
                new FakeClasseRepository(classes), new FakeAnneeScolaireRepository());

            for (var i = 0; i < 100 && !repositoryCreneaux.ObtenirCreneauxAppele; i++) await Task.Delay(10);
            for (var i = 0; i < 100 && vm.Reperes.Count == 0; i++) await Task.Delay(10);

            Assert.Equal("8h", vm.Reperes[0].Libelle);
            Assert.DoesNotContain(vm.Reperes, r => r.Libelle == "7h");
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
