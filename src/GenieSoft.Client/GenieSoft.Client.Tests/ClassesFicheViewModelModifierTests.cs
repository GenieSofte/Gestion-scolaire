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
/// Couvre ClassesFicheViewModel.ModifierAsync — avant cette revue, la fiche
/// restait figée sur l'identité d'origine (NomAffiche, SalleAffichee,
/// CycleAffiche, EffectifAffiche) même après un enregistrement réussi dans
/// la modale "Modifier" : un message invitait honnêtement à revenir à la
/// liste pour voir le résultat (RAPPORT.md §45), mais ne mettait rien à jour
/// en place — même famille de bug que BasculerActifAsync sur les fiches
/// Élève/Enseignant, alignée ici sur le même patron (demande explicite de
/// l'utilisateur après un balayage du projet).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesFicheViewModelModifierTests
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
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => Task.CompletedTask;
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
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

    [Fact]
    public async Task ModifierMetAJourLesChampsAffichesApresEnregistrementReussi()
    {
        SessionUtilisateur.Fermer();
        var carte = new ClasseCarte(
            Guid.NewGuid(), "3ème A", CycleApi.College, TypeEnseignementApi.General, 45, "Salle 2",
            Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, effectifActuel: 38);
        ContexteFicheClasse.Prochain = carte;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var vm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());

            Assert.Equal("3ème A", vm.NomAffiche);

            // ModifierCommand attend que la modale se ferme (ServiceModal.
            // OuvrirAsync) : ne pas l'attendre tout de suite, sous peine de
            // bloquer indéfiniment avant même que la modale n'ait pu s'ouvrir.
            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierClasseViewModel>(ServiceModal.Instance.ModalActif);
            modale.Nom = "4ème B";
            modale.SalleHabituelle = "Salle 9";
            modale.CycleIndex = (int)CycleApi.Lycee;
            modale.EffectifMaximum = 42;
            await modale.EnregistrerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal("4ème B", vm.NomAffiche);
            Assert.Equal("Salle 9", vm.SalleAffichee);
            Assert.Equal("Lycée", vm.CycleAffiche);
            Assert.Equal("38 / 42 élèves", vm.EffectifAffiche);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ModifierClasseViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheClasse.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
