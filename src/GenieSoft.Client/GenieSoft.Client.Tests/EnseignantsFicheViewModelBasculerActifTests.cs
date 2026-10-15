using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre EnseignantsFicheViewModel.BasculerActifAsync — corrige le bug
/// signalé par l'utilisateur : "le bouton Réactiver... c'est juste dans la
/// fiche enseignant qui se recharge pas quand on désactive ou réactive".
/// Avant ce correctif, ActifAffiche/StatutAffiche étaient des propriétés en
/// lecture seule posées une seule fois au constructeur et jamais mises à
/// jour après un ConfirmerAsync réussi — même bug qu'ElevesFicheViewModel,
/// voir ElevesFicheViewModelBasculerActifTests.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelBasculerActifTests
{
    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeStatutEnseignantRepository : IStatutEnseignantRepository
    {
        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>([]);

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeDocumentEnseignantRepository : IDocumentEnseignantRepository
    {
        public Task<IReadOnlyList<DocumentEnseignantApiDto>> ObtenirDocumentsAsync(Guid enseignantId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<DocumentEnseignantApiDto>>([]);
        public Task<Guid> DeposerDocumentAsync(Guid enseignantId, string type, string libelle, string nomFichier, byte[] contenuFichier, CancellationToken ct)
            => throw new NotSupportedException();
        public Task SupprimerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
            => throw new NotSupportedException();
        public Task<(string NomFichier, string TypeContenu, byte[] Contenu)> TelechargerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public List<(Guid EnseignantId, bool Actif)> Appels { get; } = [];

        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();

        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
        {
            Appels.Add((enseignantId, actif));
            return Task.CompletedTask;
        }
    }

    private static EnseignantsFicheViewModel CreerViewModel(EnseignantLigne enseignant, FakeEnseignantRepository enseignants)
    {
        ContexteFicheEnseignant.Prochain = enseignant;
        return new EnseignantsFicheViewModel(
            new FakeAffectationRepository(), new FakeMatiereRepository(), new FakeClasseRepository(),
            new FakeStatutEnseignantRepository(), new FakeDocumentEnseignantRepository(), enseignants);
    }

    /// <summary>Corrige le bug signalé par l'utilisateur : après confirmation
    /// de la réactivation, la fiche doit refléter le nouveau statut en place
    /// sans navigation ni rechargement manuel — ActifAffiche/StatutAffiche
    /// doivent changer.</summary>
    [Fact]
    public async Task ReactiverMetAJourActifAfficheEtStatutAfficheApresSucces()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var enseignant = new EnseignantLigne(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), actif: false);
            var enseignants = new FakeEnseignantRepository();
            var vm = CreerViewModel(enseignant, enseignants);

            Assert.False(vm.ActifAffiche);
            Assert.Equal("Inactif", vm.StatutAffiche);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            var appel = Assert.Single(enseignants.Appels);
            Assert.True(appel.Actif);
            Assert.True(vm.ActifAffiche);
            Assert.Equal("Actif", vm.StatutAffiche);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            ContexteFicheEnseignant.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
