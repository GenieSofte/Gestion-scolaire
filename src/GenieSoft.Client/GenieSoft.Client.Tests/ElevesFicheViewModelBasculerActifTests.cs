using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ElevesFicheViewModel.BasculerActifAsync — aucun test n'existait
/// pour cette commande avant cette revue. Corrige le même bug réel que
/// ElevesListeViewModel.ArchiverAsync/ReactiverAsync (2026-10-02, signalé
/// par l'utilisateur : "pourquoi archiver cet élève ne fonctionne pas") :
/// cette commande ne cherchait qu'un statut dont le Code est EXACTEMENT
/// "ACTIF"/"INACTIF", alors que le Domaine permet depuis longtemps à
/// n'importe quel statut personnalisé de compter comme actif/inactif
/// (StatutEleve.CompteCommeActif) — et qu'il n'existe aucun seed ni aucune
/// UI qui garantisse qu'un statut de code exactement "INACTIF" existe pour
/// un établissement donné.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesFicheViewModelBasculerActifTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public List<(Guid EleveId, Guid StatutId)> Appels { get; } = [];

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
        {
            Appels.Add((eleveId, nouveauStatutId));
            return Task.CompletedTask;
        }

        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository(params StatutEleveApiDto[] statuts) : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(statuts);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeTuteurRepository : ITuteurRepository
    {
        public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<TuteurApiDto>>([]);
        public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEleveTuteurRepository : IEleveTuteurRepository
    {
        public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveTuteurApiDto>>([]);
        public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeDocumentEleveRepository : IDocumentEleveRepository
    {
        public Task<IReadOnlyList<DocumentEleveApiDto>> ObtenirDocumentsEleveAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DocumentEleveApiDto>>([]);
    }

    private sealed class FakeTypeDocumentRepository : ITypeDocumentRepository
    {
        public Task<IReadOnlyList<TypeDocumentApiDto>> ObtenirTypesDocumentAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<TypeDocumentApiDto>>([]);
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EcheancierApiDto>>([]);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PaiementApiDto>>([]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ElevesFicheViewModel CreerViewModel(EleveLigne eleve, FakeEleveRepository eleves, IStatutEleveRepository statuts)
    {
        ContexteFicheEleve.Prochain = eleve;
        return new ElevesFicheViewModel(
            eleves, statuts, new FakeInscriptionRepository(), new FakeClasseRepository(), new FakeTuteurRepository(),
            new FakeEleveTuteurRepository(), new FakeDocumentEleveRepository(), new FakeTypeDocumentRepository(),
            new FakeEcheancierRepository(), new FakePaiementRepository());
    }

    /// <summary>Reproduit précisément le bug signalé : le statut "inactif"
    /// de cet établissement s'appelle "Suspendu" (pas "INACTIF") — avant ce
    /// correctif, Désactiver échouait systématiquement dans ce cas.</summary>
    [Fact]
    public async Task DesactiverTrouveUnStatutInactifMemeAvecUnCodePersonnalise()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var idSuspendu = Guid.NewGuid();
            var eleve = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", actif: true);
            var eleves = new FakeEleveRepository();
            var statuts = new FakeStatutEleveRepository(
                new StatutEleveApiDto(Guid.NewGuid(), "ADMIS", "Admis", true, CompteCommeActif: true),
                new StatutEleveApiDto(idSuspendu, "SUSPENDU", "Suspendu", true, CompteCommeActif: false));
            var vm = CreerViewModel(eleve, eleves, statuts);

            // BasculerActifAsync attend que la modale se ferme (ServiceModal.
            // ConfirmerAsync) : ne pas l'attendre tout de suite, sous peine de
            // bloquer indéfiniment avant même que la modale n'ait pu s'ouvrir.
            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            var appel = Assert.Single(eleves.Appels);
            Assert.Equal(idSuspendu, appel.StatutId);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task DesactiverEchoueProprementSiAucunStatutNeCompteCommeInactif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", actif: true);
            var eleves = new FakeEleveRepository();
            var statuts = new FakeStatutEleveRepository(
                new StatutEleveApiDto(Guid.NewGuid(), "ADMIS", "Admis", true, CompteCommeActif: true));
            var vm = CreerViewModel(eleve, eleves, statuts);

            // La modale reste OUVERTE sur un échec (ConfirmationViewModel,
            // voir sa doc) : la tâche de BasculerActifAsync ne se termine
            // donc jamais ici — ne surtout pas l'attendre.
            _ = vm.BasculerActifCommand.ExecuteAsync(null);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);

            Assert.Empty(eleves.Appels);
            Assert.Equal("Aucun statut inactif n'est configuré pour cet établissement.", confirmation.MessageErreur);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Corrige le bug signalé par l'utilisateur : "le bouton
    /// Réactiver... c'est juste dans la fiche enseignant [et élève] qui se
    /// recharge pas quand on désactive ou réactive". Après confirmation, la
    /// fiche doit refléter le nouveau statut sans navigation ni rechargement
    /// manuel — ActifAffiche/StatutAffiche doivent changer en place.</summary>
    [Fact]
    public async Task ReactiverMetAJourActifAfficheEtStatutAfficheApresSucces()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", actif: false);
            var eleves = new FakeEleveRepository();
            var statuts = new FakeStatutEleveRepository(
                new StatutEleveApiDto(Guid.NewGuid(), "ACTIF", "Actif", true, CompteCommeActif: true));
            var vm = CreerViewModel(eleve, eleves, statuts);

            Assert.False(vm.ActifAffiche);
            Assert.Equal("Inactif", vm.StatutAffiche);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Single(eleves.Appels);
            Assert.True(vm.ActifAffiche);
            Assert.Equal("Actif", vm.StatutAffiche);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
