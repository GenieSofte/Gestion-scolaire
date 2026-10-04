using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre la commande VoirTableauDeBord ajoutée le 2026-09-23 —
/// même patron que EnseignantsListeViewModel.VoirEmploiDuTemps.</summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelTests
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
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException();
    }

    [Fact]
    public void VoirTableauDeBordPoseLeContexteEtDemandeLaNavigation()
    {
        ContexteFicheEnseignant.Prochain = null;
        ContexteTableauDeBordEnseignant.Prochain = null;
        try
        {
            var enseignant = new EnseignantLigne(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), true);
            ContexteFicheEnseignant.Prochain = enseignant;

            var vm = new EnseignantsFicheViewModel(
                new FakeAffectationRepository(),
                new FakeMatiereRepository(),
                new FakeClasseRepository(),
                new FakeStatutEnseignantRepository(),
                new FakeDocumentEnseignantRepository(),
                new FakeEnseignantRepository());
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirTableauDeBordCommand.Execute(null);

            // Même référence transmise, jamais reconstruite (voir C2 du brief
            // de revue finale) : un aller-retour Fiche -> Tableau de bord ->
            // Modifier ne doit pas dégrader l'enseignant (StatutId/Actif/
            // Telephone/Qualification/Specialite).
            Assert.Same(enseignant, ContexteTableauDeBordEnseignant.Prochain);
            Assert.Equal("enseignants-tableau-de-bord", ecranDemande);
        }
        finally
        {
            ContexteFicheEnseignant.Prochain = null;
            ContexteTableauDeBordEnseignant.Prochain = null;
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new EnseignantsFicheViewModel();

        Assert.NotNull(vm);
    }
}
