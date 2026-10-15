using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre EnseignantsFicheViewModel.DeposerDocumentAsync — avant cette
/// revue, un fichier trop volumineux n'était refusé que côté serveur
/// (<c>[RequestSizeLimit]</c> sur DocumentsEnseignantController.Deposer,
/// 10 Mo) et retombait sur le message générique "L'Api a répondu avec une
/// erreur (413)." (ServiceApiBase.LireMessageErreurAsync n'a aucun message
/// dédié pour ce cas, le corps d'un 413 Kestrel n'étant pas du JSON) —
/// exactement le genre de message technique que l'utilisateur a demandé
/// d'éviter. Un refus client avec un message personnalisé, avant même
/// d'appeler le repository, corrige ça.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelDeposerDocumentTests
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
        public int AppelsDepot { get; private set; }

        public Task<IReadOnlyList<DocumentEnseignantApiDto>> ObtenirDocumentsAsync(Guid enseignantId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<DocumentEnseignantApiDto>>([]);

        public Task<Guid> DeposerDocumentAsync(Guid enseignantId, string type, string libelle, string nomFichier, byte[] contenuFichier, CancellationToken ct)
        {
            AppelsDepot++;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task SupprimerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
            => throw new NotSupportedException();
        public Task<(string NomFichier, string TypeContenu, byte[] Contenu)> TelechargerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private static EnseignantsFicheViewModel CreerViewModel(EnseignantLigne enseignant, FakeDocumentEnseignantRepository documents)
    {
        ContexteFicheEnseignant.Prochain = enseignant;
        return new EnseignantsFicheViewModel(
            new FakeAffectationRepository(), new FakeMatiereRepository(), new FakeClasseRepository(),
            new FakeStatutEnseignantRepository(), documents, new FakeEnseignantRepository());
    }

    [Fact]
    public async Task DeposerDocumentRefuseUnFichierTropVolumineuxSansAppelerLeRepository()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var enseignant = new EnseignantLigne(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), actif: true);
            var documents = new FakeDocumentEnseignantRepository();
            var vm = CreerViewModel(enseignant, documents);

            var contenuTropVolumineux = new byte[10 * 1024 * 1024 + 1];
            await vm.DeposerDocumentAsync("diplome", "diplome.pdf", "application/pdf", contenuTropVolumineux);

            Assert.Equal(0, documents.AppelsDepot);
            Assert.Equal(
                "Le fichier « diplome.pdf » (10 Mo) dépasse la taille maximale autorisée (10 Mo).",
                vm.ErreurDocument);
        }
        finally
        {
            ContexteFicheEnseignant.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task DeposerDocumentAccepteUnFichierDansLaLimite()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var enseignant = new EnseignantLigne(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), actif: true);
            var documents = new FakeDocumentEnseignantRepository();
            var vm = CreerViewModel(enseignant, documents);

            var contenuNormal = new byte[1024];
            await vm.DeposerDocumentAsync("diplome", "diplome.pdf", "application/pdf", contenuNormal);

            Assert.Equal(1, documents.AppelsDepot);
            Assert.Null(vm.ErreurDocument);
        }
        finally
        {
            ContexteFicheEnseignant.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
