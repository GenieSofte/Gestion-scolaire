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
/// Couvre ClassesFicheViewModel.ArchiverCommand/ReactiverCommand — le bouton
/// "Archiver la classe" du menu "…" était jusqu'ici entièrement inerte
/// (Point 7.5 de l'audit, PLAN/RECOMMANDATIONS.md, 2026-10-19).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesFicheViewModelArchivageTests
{
    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Guid? ClasseArchivee { get; private set; }
        public Guid? ClasseReactivee { get; private set; }

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct)
        {
            ClasseArchivee = classeId;
            return Task.CompletedTask;
        }

        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct)
        {
            ClasseReactivee = classeId;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>([]);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakePresenceRepository : IPresenceRepository
    {
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PresenceApiDto>>([]);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static ClassesFicheViewModel CreerViewModel(FakeClasseRepository classes, ClasseCarte carte)
    {
        ContexteFicheClasse.Prochain = carte;
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ClassesFicheViewModel(
            new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
            new FakeEnseignantRepository(), new FakeEleveRepository(), classes,
            new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());
    }

    [Fact]
    public async Task ArchiverAsyncAppelleLeRepositoryEtBasculeLeStatut()
    {
        SessionUtilisateur.Fermer();
        var idClasse = Guid.NewGuid();
        var carte = new ClasseCarte(
            idClasse, "3ème A", CycleApi.College, TypeEnseignementApi.General, 45, "Salle 2",
            Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, effectifActuel: 38, estSupprime: false);
        var repo = new FakeClasseRepository();
        try
        {
            var vm = CreerViewModel(repo, carte);
            Assert.True(vm.EstActive);
            Assert.False(vm.EstArchivee);

            var tache = vm.ArchiverCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(idClasse, repo.ClasseArchivee);
            Assert.True(vm.EstArchivee);
            Assert.False(vm.EstActive);
            Assert.Equal("3ème A a été archivée.", vm.MessageConfirmation);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ConfirmationViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheClasse.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ReactiverAsyncAppelleLeRepositoryEtBasculeLeStatut()
    {
        SessionUtilisateur.Fermer();
        var idClasse = Guid.NewGuid();
        var carte = new ClasseCarte(
            idClasse, "3ème A", CycleApi.College, TypeEnseignementApi.General, 45, "Salle 2",
            Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, effectifActuel: 38, estSupprime: true);
        var repo = new FakeClasseRepository();
        try
        {
            var vm = CreerViewModel(repo, carte);
            Assert.True(vm.EstArchivee);

            var tache = vm.ReactiverCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(idClasse, repo.ClasseReactivee);
            Assert.True(vm.EstActive);
            Assert.False(vm.EstArchivee);
            Assert.Equal("3ème A est de nouveau active.", vm.MessageConfirmation);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ConfirmationViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheClasse.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
