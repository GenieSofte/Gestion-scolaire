using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Le volet de consultation de ClassesListeView.axaml (2026-09-20, même
/// patron qu'ElevesListeViewVoletTests/EnseignantsListeViewModelFiltreTests) :
/// sélectionner une carte alimente CarteConsultee (posé par
/// ClassesListeView.axaml.cs, un ItemsControl n'a pas de SelectedItem),
/// OuvrirFicheCompleteCommand pose ContexteFicheClasse.Prochain puis demande
/// la navigation "classes-fiche", et ClassesFicheViewModel consomme ce
/// contexte pour afficher l'identité réelle. Couvre aussi le calcul
/// titulaire/effectif (même jour, voir le commentaire de tête de ClasseCarte)
/// à partir des affectations d'enseignants et des inscriptions.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesListeViewModelVoletTests
{
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdMatiere = Guid.NewGuid();

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [
                new ClasseApiDto(IdClasse, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), 2, CycleApi.College, TypeEnseignementApi.General, "Salle 1"),
            ]);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>(
            [
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant, IdClasse, IdMatiere, Guid.NewGuid(), null, null, ProfesseurPrincipal: true),
            ]);

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakePresenceRepository : IPresenceRepository
    {
        public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PresenceApiDto>>([]);
        public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => Task.CompletedTask;
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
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

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>(
            [
                new InscriptionApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            ]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([new MatiereApiDto(IdMatiere, "Mathématiques", null)]);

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
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
            [
                new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null),
            ]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static ClassesListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ClassesListeViewModel(
            new FakeClasseRepository(), new FakeAffectationRepository(), new FakeInscriptionRepository(),
            new FakeMatiereRepository(), new FakeEnseignantRepository(), new DepotAnneesScolairesVide());
    }

    [Fact]
    public void SelectionnerUneCarteActiveLOuvertureDeLaFicheComplete()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.False(vm.OuvrirFicheCompleteCommand.CanExecute(null));

            vm.CarteConsultee = vm.ClassesCollege[0];

            Assert.True(vm.OuvrirFicheCompleteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FermerConsultationReinitialiseCarteConsultee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.CarteConsultee = vm.ClassesCollege[0];

            vm.FermerConsultationCommand.Execute(null);

            Assert.Null(vm.CarteConsultee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void OuvrirFicheCompleteTransmetLIdentiteReelleAContexteFicheClasse()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = null;
        try
        {
            var vm = CreerViewModelConnecte();
            var carte = vm.ClassesCollege[0];
            vm.CarteConsultee = carte;

            vm.OuvrirFicheCompleteCommand.Execute(null);

            Assert.Same(carte, ContexteFicheClasse.Prochain);

            var ficheVm = new ClassesFicheViewModel(
                new FakeAffectationRepository(), new FakeInscriptionRepository(), new FakeMatiereRepository(),
                new FakeEnseignantRepository(), new FakeEleveRepository(), new FakeClasseRepository(),
                new FakeNiveauClasseRepository(), new FakeAnneeScolaireRepository(), new FakePresenceRepository(), new DepotCreneauxFixe());
            Assert.Equal(carte.Nom, ficheVm.NomAffiche);
            Assert.Equal(carte.TypeEnseignementLibelle, ficheVm.TypeAffiche);
            Assert.Equal(carte.TexteEffectif, ficheVm.EffectifAffiche);
            Assert.Null(ContexteFicheClasse.Prochain);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }

    [Fact]
    public void CalculeLeTitulaireEtLEffectifReelsAPartirDesAffectationsEtInscriptions()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            var carte = vm.ClassesCollege[0];

            Assert.True(carte.ATitulaire);
            Assert.Equal("Halima Issoufou", carte.TitulaireNom);
            Assert.Equal("Titulaire · Mathématiques", carte.TitulaireDetailAffiche);
            Assert.Equal(1, carte.EffectifActuel);
            Assert.Equal("1 / 2 élèves", carte.TexteEffectif);
            Assert.Equal(50d, carte.PourcentageRemplissage);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
