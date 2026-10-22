using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le Point 7.5 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19,
/// mécanisme transverse Archiver/Réactiver) : Classe n'avait jusqu'ici aucune
/// notion d'archivage côté client (ni filtre de statut, ni commande).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesListeViewModelArchivageTests
{
    private static readonly Guid IdClasseActive = Guid.NewGuid();
    private static readonly Guid IdClasseArchivee = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdMatiere = Guid.NewGuid();

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public List<Guid> ClassesArchivees { get; } = [];
        public List<Guid> ClassesReactivees { get; } = [];

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [
                new ClasseApiDto(IdClasseActive, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), 30, CycleApi.College, TypeEnseignementApi.General, "Salle 1", EstSupprime: false),
                new ClasseApiDto(IdClasseArchivee, "6ème B", Guid.NewGuid(), null, Guid.NewGuid(), 30, CycleApi.College, TypeEnseignementApi.General, "Salle 2", EstSupprime: true),
            ]);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct)
        {
            ClassesArchivees.Add(classeId);
            return Task.CompletedTask;
        }

        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct)
        {
            ClassesReactivees.Add(classeId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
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

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
                [new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private static (ClassesListeViewModel Vm, FakeClasseRepository Repo) CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        var repo = new FakeClasseRepository();
        var vm = new ClassesListeViewModel(
            repo, new FakeAffectationRepository(), new FakeInscriptionRepository(),
            new FakeMatiereRepository(), new FakeEnseignantRepository(), new DepotAnneesScolairesVide());
        return (vm, repo);
    }

    [Fact]
    public void LeFiltreToutesMontreLesClassesActivesEtArchivees()
    {
        try
        {
            var (vm, _) = CreerViewModelConnecte();

            Assert.Equal(2, vm.ClassesCollege.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeFiltreActivesNeMontreQueLesClassesNonArchivees()
    {
        try
        {
            var (vm, _) = CreerViewModelConnecte();

            vm.FiltreStatut = FiltreStatutClasse.Actives;

            Assert.Single(vm.ClassesCollege);
            Assert.Equal("6ème A", vm.ClassesCollege[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeFiltreArchiveesNeMontreQueLesClassesArchivees()
    {
        try
        {
            var (vm, _) = CreerViewModelConnecte();

            vm.FiltreStatut = FiltreStatutClasse.Archivees;

            Assert.Single(vm.ClassesCollege);
            Assert.Equal("6ème B", vm.ClassesCollege[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ArchiverClasseAsyncAppelleLeRepositoryPuisRechargeEtAfficheUnMessage()
    {
        try
        {
            var (vm, repo) = CreerViewModelConnecte();
            var carte = vm.ClassesCollege[0];

            var tache = vm.ArchiverClasseCommand.ExecuteAsync(carte);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(IdClasseActive, Assert.Single(repo.ClassesArchivees));
            Assert.Equal("La classe 6ème A a été archivée.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverClasseAsyncAppelleLeRepositoryPuisRechargeEtAfficheUnMessage()
    {
        try
        {
            var (vm, repo) = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutClasse.Archivees;
            var carte = vm.ClassesCollege[0];

            var tache = vm.ReactiverClasseCommand.ExecuteAsync(carte);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(IdClasseArchivee, Assert.Single(repo.ClassesReactivees));
            Assert.Equal("La classe 6ème B est de nouveau active.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
