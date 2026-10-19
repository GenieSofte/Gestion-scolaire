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
/// Couvre MatieresFicheViewModel.ModifierAsync — avant cette revue, la fiche
/// restait figée sur l'identité d'origine (NomAffiche, Code, CodeAffiche,
/// Initiales) même après un enregistrement réussi dans la modale
/// "Modifier" : un message invitait honnêtement à revenir à la liste pour
/// voir le résultat (RAPPORT.md §54), mais ne mettait rien à jour en place —
/// même famille de bug que BasculerActifAsync sur les fiches Élève/
/// Enseignant, alignée ici sur le même patron (demande explicite de
/// l'utilisateur après un balayage du projet).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class MatieresFicheViewModelModifierTests
{
    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => Task.CompletedTask;
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeCoefficientMatiereRepository : ICoefficientMatiereRepository
    {
        public Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<CoefficientMatiereApiDto>>([]);
        public Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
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
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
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

    [Fact]
    public async Task ModifierMetAJourLesChampsAffichesApresEnregistrementReussi()
    {
        SessionUtilisateur.Fermer();
        var ligne = new MatiereLigne(Guid.NewGuid(), "Mathématiques", "MATH", "Non configuré", "—", 0, 0);
        ContexteFicheMatiere.Prochain = ligne;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new MatieresFicheViewModel(
                new FakeMatiereRepository(), new FakeCoefficientMatiereRepository(), new FakeNiveauClasseRepository(),
                new FakeAnneeScolaireRepository(), new FakeAffectationRepository(), new FakeClasseRepository(),
                new FakeEnseignantRepository());

            Assert.Equal("Mathématiques", vm.NomAffiche);
            Assert.Equal("Code MATH", vm.CodeAffiche);

            // ModifierCommand attend que la modale se ferme (ServiceModal.
            // OuvrirAsync) : ne pas l'attendre tout de suite, sous peine de
            // bloquer indéfiniment avant même que la modale n'ait pu s'ouvrir.
            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierMatiereViewModel>(ServiceModal.Instance.ModalActif);
            modale.Nom = "Physique-Chimie";
            modale.Code = "PC";
            await modale.EnregistrerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal("Physique-Chimie", vm.NomAffiche);
            Assert.Equal("PC", vm.Code);
            Assert.Equal("Code PC", vm.CodeAffiche);
            Assert.Equal("PH", vm.Initiales);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ModifierMatiereViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheMatiere.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
