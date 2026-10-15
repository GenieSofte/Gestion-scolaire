using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ElevesFicheViewModel.ModifierAsync — avant cette revue, la fiche
/// restait figée sur l'identité d'origine (NomAffiche, DateNaissanceAffichee,
/// SexeAffiche) même après un enregistrement réussi dans la modale
/// "Modifier", exactement la même famille de bug que BasculerActifAsync
/// (voir ElevesFicheViewModelBasculerActifTests).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesFicheViewModelModifierTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();

        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
            => Task.CompletedTask;
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([]);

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

    /// <summary>Corrige le bug signalé en discutant du bouton Réactiver :
    /// même famille de défaut, étendue aux champs modifiables de l'identité
    /// (Nom/Date de naissance/Sexe) — après un enregistrement réussi dans la
    /// modale "Modifier", la fiche doit refléter les nouvelles valeurs sans
    /// navigation ni rechargement manuel.</summary>
    [Fact]
    public async Task ModifierMetAJourLesChampsAffichesApresEnregistrementReussi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(
                Guid.NewGuid(), "Awa", "Kader", "M-0001", actif: true,
                dateNaissance: new DateTime(2010, 3, 15), sexe: "Féminin");
            ContexteFicheEleve.Prochain = eleve;

            var vm = new ElevesFicheViewModel(
                new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(),
                new FakeClasseRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
                new FakeDocumentEleveRepository(), new FakeTypeDocumentRepository(), new FakeEcheancierRepository(),
                new FakePaiementRepository());

            Assert.Equal("Awa Kader", vm.NomAffiche);

            // ModifierCommand attend que la modale se ferme (ServiceModal.
            // OuvrirAsync) : ne pas l'attendre tout de suite, sous peine de
            // bloquer indéfiniment avant même que la modale n'ait pu s'ouvrir.
            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierEleveViewModel>(ServiceModal.Instance.ModalActif);
            modale.Prenom = "Fatouma";
            modale.Nom = "Alio";
            modale.DateNaissance = new DateTimeOffset(new DateTime(2011, 6, 1));
            modale.SexeIndex = 1; // Masculin
            await modale.EnregistrerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal("Fatouma Alio", vm.NomAffiche);
            Assert.Equal("FA", vm.InitialesAffichees);
            Assert.Equal("01/06/2011", vm.DateNaissanceAffichee);
            Assert.Equal("Masculin", vm.SexeAffiche);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ModifierEleveViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
