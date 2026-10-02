using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le bloc "Classe" optionnel ajouté à ElevesNouveauViewModel le
/// 2026-10-02 (recommandation d'équipe — voir le commentaire de tête du
/// ViewModel) : rempli, il doit déclencher POST /api/inscriptions juste après
/// la création de l'élève, sans jamais empêcher cette dernière si
/// l'inscription elle-même échoue.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesNouveauViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdStatut = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnneeDeLaClasse = Guid.NewGuid();
    private static readonly Guid IdEleveCree = Guid.NewGuid();

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public List<CreerEleveApiRequest> Creations { get; } = [];

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            return Task.FromResult(IdEleveCree);
        }

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([new StatutEleveApiDto(IdStatut, "ACTIF", "Actif", true)]);
    }

    private sealed class FakeTuteurRepository : ITuteurRepository
    {
        public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TuteurApiDto>>([]);
        public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test (bloc Tuteur laissé vide).");
    }

    private sealed class FakeEleveTuteurRepository : IEleveTuteurRepository
    {
        public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveTuteurApiDto>>([]);
        public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test (bloc Tuteur laissé vide).");
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([
                new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null),
            ]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Lève l'exception fournie à chaque appel (ou aucune si null) — permet de
    /// tester aussi bien le succès que l'échec de l'inscription sans dupliquer le faux.</summary>
    private sealed class FakeInscriptionRepository(Exception? echecCreation = null) : IInscriptionRepository
    {
        public List<CreerInscriptionApiRequest> Creations { get; } = [];

        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            if (echecCreation is not null) throw echecCreation;
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakeServicePhotoEleve : IServicePhotoEleve
    {
        public Task<string> EnregistrerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public string? ResoudreChemin(string? nomFichier) => null;
    }

    private static async Task<(ElevesNouveauViewModel Vm, FakeEleveRepository Eleves, FakeInscriptionRepository Inscriptions)> CreerViewModelPretAsync(
        Exception? echecInscription = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
        var eleves = new FakeEleveRepository();
        var inscriptions = new FakeInscriptionRepository(echecInscription);
        var vm = new ElevesNouveauViewModel(
            eleves, new FakeStatutEleveRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
            new FakeClasseRepository(), inscriptions, new FakeServicePhotoEleve());

        for (var i = 0; i < 100 && vm.EstChargementStatuts; i++) await Task.Delay(10);

        vm.Matricule = "NE-0001";
        vm.Prenom = "Aïcha";
        vm.Nom = "Boubacar";
        vm.DateNaissance = new DateTimeOffset(2010, 1, 1, 0, 0, 0, TimeSpan.Zero);
        vm.StatutSelectionne = new StatutEleveApiDto(IdStatut, "ACTIF", "Actif", true);

        return (vm, eleves, inscriptions);
    }

    [Fact]
    public async Task Classe_non_selectionnee_ne_cree_aucune_inscription()
    {
        try
        {
            var (vm, eleves, inscriptions) = await CreerViewModelPretAsync();

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Single(eleves.Creations);
            Assert.Empty(inscriptions.Creations);
            Assert.Equal("Élève inscrit avec succès.", vm.StatutFormulaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Classe_selectionnee_cree_une_inscription_Nouvelle_apres_leleve_puis_se_reinitialise()
    {
        try
        {
            var (vm, eleves, inscriptions) = await CreerViewModelPretAsync();
            vm.ClasseSelectionnee = new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null);

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Single(eleves.Creations);
            Assert.Single(inscriptions.Creations);
            var requete = inscriptions.Creations[0];
            Assert.Equal(IdEleveCree, requete.EleveId);
            Assert.Equal(IdClasse, requete.ClasseId);
            Assert.Equal(IdAnneeDeLaClasse, requete.AnneeScolaireId);
            Assert.Equal(TypeInscriptionApi.Nouvelle, requete.TypeInscription);
            Assert.Equal("Élève inscrit avec succès.", vm.StatutFormulaire);
            Assert.Null(vm.ClasseSelectionnee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Echec_de_linscription_naffecte_pas_la_creation_de_leleve_et_avertit()
    {
        try
        {
            var (vm, eleves, inscriptions) = await CreerViewModelPretAsync(
                echecInscription: new AppelApiEchoueException("La classe est déjà pleine."));
            vm.ClasseSelectionnee = new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null);

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Single(eleves.Creations);
            Assert.Single(inscriptions.Creations);
            Assert.Contains("Élève inscrit avec succès.", vm.StatutFormulaire);
            Assert.Contains("L'affectation à la classe n'a pas pu être enregistrée", vm.StatutFormulaire);
            Assert.Contains("La classe est déjà pleine.", vm.StatutFormulaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
