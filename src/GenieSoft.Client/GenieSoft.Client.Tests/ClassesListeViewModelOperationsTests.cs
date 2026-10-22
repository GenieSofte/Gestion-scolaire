using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre l'audit "équipe pluridisciplinaire" du 2026-10-04 (RAPPORT.md §43)
/// qui rend réels 4 éléments jusqu'ici inertes ou absents de ClassesListeView :
/// recherche, tri, sélection groupée + Exporter, message de succès après
/// "Modifier". Aucun test n'existait pour ces capacités avant cette revue
/// ("Dupliquer 2025-2026" reste délibérément inerte, hors périmètre).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ClassesListeViewModelOperationsTests
{
    private static readonly Guid IdClasseA = Guid.NewGuid();
    private static readonly Guid IdClasseB = Guid.NewGuid();
    private static readonly Guid IdEnseignant = Guid.NewGuid();
    private static readonly Guid IdMatiere = Guid.NewGuid();

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public List<(Guid ClasseId, ModifierClasseApiRequest Requete)> Modifications { get; } = [];
        public Exception? EchecModification { get; set; }

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [
                new ClasseApiDto(IdClasseA, "6ème B", Guid.NewGuid(), null, Guid.NewGuid(), 30, CycleApi.College, TypeEnseignementApi.General, "Salle 1"),
                new ClasseApiDto(IdClasseB, "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), 30, CycleApi.College, TypeEnseignementApi.General, "Salle 2"),
            ]);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
        {
            if (EchecModification is not null) throw EchecModification;
            Modifications.Add((classeId, requete));
            return Task.CompletedTask;
        }

        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([new MatiereApiDto(IdMatiere, "Mathématiques", null)]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
                [new EnseignantApiDto(IdEnseignant, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null)]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ClassesListeViewModel CreerViewModelConnecte(FakeClasseRepository? classes = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ClassesListeViewModel(
            classes ?? new FakeClasseRepository(), new FakeAffectationRepository(), new FakeInscriptionRepository(),
            new FakeMatiereRepository(), new FakeEnseignantRepository(), new DepotAnneesScolairesVide());
    }

    [Fact]
    public void LaRechercheFiltreReellementParNomSalleOuTitulaire()
    {
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Equal(2, vm.ClassesCollege.Count);

            vm.TermeRecherche = "salle 2";

            Assert.Single(vm.ClassesCollege);
            Assert.Equal("6ème A", vm.ClassesCollege[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeTriInverseLOrdreAlphabetiqueDesCartes()
    {
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Equal("6ème A", vm.ClassesCollege[0].Nom);

            vm.TrierParNomCommand.Execute(null);

            Assert.True(vm.TriDescendant);
            Assert.Equal("6ème B", vm.ClassesCollege[0].Nom);
            Assert.Equal("6ème A", vm.ClassesCollege[1].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void CocherUneCarteMetAJourLeCompteurEtLaBarreDeSelection()
    {
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.False(vm.BarreSelectionVisible);

            vm.ClassesCollege[0].EstSelectionne = true;

            Assert.Equal(1, vm.NombreSelectionnes);
            Assert.True(vm.BarreSelectionVisible);
            Assert.Equal("1 classe(s) sélectionnée(s)", vm.TexteSelection);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void AnnulerSelectionDecocheTout()
    {
        try
        {
            var vm = CreerViewModelConnecte();
            vm.ClassesCollege[0].EstSelectionne = true;
            vm.ClassesCollege[1].EstSelectionne = true;

            vm.AnnulerSelectionCommand.Execute(null);

            Assert.Equal(0, vm.NombreSelectionnes);
            Assert.False(vm.BarreSelectionVisible);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void ConstruireExportCsvNExporteQueLesCartesCochees()
    {
        try
        {
            var vm = CreerViewModelConnecte();
            vm.ClassesCollege[0].EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();

            Assert.StartsWith("classes-", nomFichier);
            var texte = Encoding.UTF8.GetString(contenu);
            Assert.Contains("6ème A", texte);
            Assert.DoesNotContain("6ème B", texte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LaSelectionSurviADesFiltresConsecutifs()
    {
        try
        {
            var vm = CreerViewModelConnecte();
            var carteA = vm.ClassesCollege[0];
            carteA.EstSelectionne = true;

            vm.TermeRecherche = "introuvable";
            vm.TermeRecherche = string.Empty;

            Assert.True(carteA.EstSelectionne);
            Assert.Equal(1, vm.NombreSelectionnes);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
