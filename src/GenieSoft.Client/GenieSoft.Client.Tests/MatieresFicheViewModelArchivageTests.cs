using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre MatieresFicheViewModel.ArchiverCommand/ReactiverCommand — "Archiver la
/// matière" était conçu comme une suppression logique définitive avant le Point 10.1
/// de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19) : aucune réactivation n'existait.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class MatieresFicheViewModelArchivageTests
{
    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Guid? MatiereArchivee { get; private set; }
        public Guid? MatiereReactivee { get; private set; }

        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
        {
            MatiereArchivee = matiereId;
            return Task.CompletedTask;
        }

        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
        {
            MatiereReactivee = matiereId;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCoefficientMatiereRepository : ICoefficientMatiereRepository
    {
        public Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<CoefficientMatiereApiDto>>([]);
        public Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>([]);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private static MatieresFicheViewModel CreerViewModel(FakeMatiereRepository matieres, MatiereLigne ligne)
    {
        ContexteFicheMatiere.Prochain = ligne;
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new MatieresFicheViewModel(
            matieres, new FakeCoefficientMatiereRepository(), new FakeNiveauClasseRepository(),
            new FakeAnneeScolaireRepository(), new FakeAffectationRepository(), new FakeClasseRepository(), new FakeEnseignantRepository());
    }

    [Fact]
    public async Task ArchiverAsyncAppelleLeRepositoryEtBasculeLeStatut()
    {
        SessionUtilisateur.Fermer();
        var idMatiere = Guid.NewGuid();
        var ligne = new MatiereLigne(idMatiere, "Mathématiques", "MATH", "Non configuré", "—", 0, 0, estSupprime: false);
        var repo = new FakeMatiereRepository();
        try
        {
            var vm = CreerViewModel(repo, ligne);
            Assert.True(vm.EstActive);

            var tache = vm.ArchiverCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(idMatiere, repo.MatiereArchivee);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ConfirmationViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheMatiere.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ReactiverAsyncAppelleLeRepositoryEtBasculeLeStatut()
    {
        SessionUtilisateur.Fermer();
        var idMatiere = Guid.NewGuid();
        var ligne = new MatiereLigne(idMatiere, "Latin", "LAT", "Non configuré", "—", 0, 0, estSupprime: true);
        var repo = new FakeMatiereRepository();
        try
        {
            var vm = CreerViewModel(repo, ligne);
            Assert.True(vm.EstArchivee);

            var tache = vm.ReactiverCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(idMatiere, repo.MatiereReactivee);
            Assert.True(vm.EstActive);
            Assert.False(vm.EstArchivee);
            Assert.Equal("Latin est de nouveau active.", vm.MessageConfirmation);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ConfirmationViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheMatiere.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
