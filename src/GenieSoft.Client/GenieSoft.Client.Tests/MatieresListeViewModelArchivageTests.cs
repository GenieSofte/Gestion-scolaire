using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le Point 10.1 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19) : jusqu'ici,
/// l'archivage d'une matière était conçu comme une suppression logique DÉFINITIVE —
/// aucune réactivation n'existait à aucun niveau. Même patron que
/// ClassesListeViewModelArchivageTests (Point 7.5).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class MatieresListeViewModelArchivageTests
{
    private static readonly Guid IdMatiereActive = Guid.NewGuid();
    private static readonly Guid IdMatiereArchivee = Guid.NewGuid();

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public List<Guid> MatieresArchivees { get; } = [];
        public List<Guid> MatieresReactivees { get; } = [];

        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>(
            [
                new MatiereApiDto(IdMatiereActive, "Mathématiques", "MATH", EstSupprime: false),
                new MatiereApiDto(IdMatiereArchivee, "Latin", "LAT", EstSupprime: true),
            ]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
        {
            MatieresArchivees.Add(matiereId);
            return Task.CompletedTask;
        }

        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
        {
            MatieresReactivees.Add(matiereId);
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

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private static (MatieresListeViewModel Vm, FakeMatiereRepository Repo) CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        var repo = new FakeMatiereRepository();
        var vm = new MatieresListeViewModel(repo, new FakeCoefficientMatiereRepository(), new FakeNiveauClasseRepository(), new FakeAffectationRepository());
        return (vm, repo);
    }

    [Fact]
    public void LeFiltreToutesMontreLesMatieresActivesEtArchivees()
    {
        try
        {
            var (vm, _) = CreerViewModelConnecte();

            Assert.Equal(2, vm.LignesAffichees.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeFiltreActivesNeMontreQueLesMatieresNonArchivees()
    {
        try
        {
            var (vm, _) = CreerViewModelConnecte();

            vm.FiltreStatut = FiltreStatutMatiere.Actives;

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Mathématiques", vm.LignesAffichees[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeFiltreArchiveesNeMontreQueLesMatieresArchivees()
    {
        try
        {
            var (vm, _) = CreerViewModelConnecte();

            vm.FiltreStatut = FiltreStatutMatiere.Archivees;

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Latin", vm.LignesAffichees[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Annuler_dans_la_notification_reactive_la_matiere_sans_nouvelle_confirmation()
    {
        try
        {
            var (vm, repo) = CreerViewModelConnecte();
            var ligne = vm.LignesAffichees.First(l => l.Nom == "Mathématiques");
            var tache = vm.ArchiverCommand.ExecuteAsync(ligne);
            await Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif).ConfirmerCommand.ExecuteAsync(null);
            await tache;

            var notification = ServiceNotifications.Instance.Actives.Last(n => n.PeutAnnuler);
            await notification.AnnulerCommand.ExecuteAsync(null);

            Assert.Equal(IdMatiereActive, Assert.Single(repo.MatieresReactivees));
            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("La matière Mathématiques est de nouveau active.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); ServiceNotifications.Instance.Actives.Clear(); }
    }

    [Fact]
    public async Task ArchiverAsyncAppelleLeRepositoryPuisRechargeEtAfficheUnMessage()
    {
        try
        {
            var (vm, repo) = CreerViewModelConnecte();
            var ligne = vm.LignesAffichees.First(l => l.Nom == "Mathématiques");

            var tache = vm.ArchiverCommand.ExecuteAsync(ligne);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(IdMatiereActive, Assert.Single(repo.MatieresArchivees));
            Assert.Equal("La matière Mathématiques a été archivée.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverAsyncAppelleLeRepositoryPuisRechargeEtAfficheUnMessage()
    {
        try
        {
            var (vm, repo) = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutMatiere.Archivees;
            var ligne = vm.LignesAffichees.First(l => l.Nom == "Latin");

            var tache = vm.ReactiverCommand.ExecuteAsync(ligne);
            var modal = Assert.IsType<ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await modal.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(IdMatiereArchivee, Assert.Single(repo.MatieresReactivees));
            Assert.Equal("La matière Latin est de nouveau active.", vm.MessageConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
