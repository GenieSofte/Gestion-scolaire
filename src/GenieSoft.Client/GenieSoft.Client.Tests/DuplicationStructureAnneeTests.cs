using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Point 7.4 de l'audit (PLAN/RECOMMANDATIONS.md) : « Dupliquer 2025-2026 » ne
/// faisait rien. Ces tests couvrent le choix des deux années (en cours → suivante)
/// et la copie de la structure d'une année vers la suivante : classes actives avec
/// leurs matières et leurs enseignants, jamais les élèves.
/// </summary>
public class DuplicationStructureAnneeTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static readonly AnneeScolaireApiDto Annee2425 = new(Guid.NewGuid(), "2024-2025", new DateTime(2024, 9, 1), new DateTime(2025, 6, 30));
    private static readonly AnneeScolaireApiDto Annee2526 = new(Guid.NewGuid(), "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30));
    private static readonly AnneeScolaireApiDto Annee2627 = new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30));

    private static readonly Guid IdNiveau = Guid.NewGuid();
    private static readonly Guid IdFiliere = Guid.NewGuid();
    private static readonly Guid IdEnseignantActif = Guid.NewGuid();
    private static readonly Guid IdEnseignantInactif = Guid.NewGuid();
    private static readonly Guid IdMatiereMaths = Guid.NewGuid();
    private static readonly Guid IdMatiereFrancais = Guid.NewGuid();
    private static readonly Guid IdMatiereArchivee = Guid.NewGuid();

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public List<CreerClasseApiRequest> Creations { get; } = [];
        public HashSet<string> NomsEnEchec { get; } = [];

        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
        {
            if (NomsEnEchec.Contains(requete.Nom)) throw new DomainException("Le niveau de classe est introuvable.");
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public List<CreerAffectationEnseignantApiRequest> Creations { get; } = [];
        public Guid? MatiereEnEchec { get; set; }

        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
        {
            if (requete.MatiereId == MatiereEnEchec) throw new AppelApiEchoueException("Cette matière ne peut pas être affectée.");
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static readonly IReadOnlyList<EnseignantApiDto> Enseignants =
    [
        new(IdEnseignantActif, "Halima", "Issoufou", Guid.NewGuid(), true, null, null, null, null, null),
        new(IdEnseignantInactif, "Moussa", "Abdou", Guid.NewGuid(), false, null, null, null, null, null),
    ];

    private static readonly IReadOnlyList<MatiereApiDto> Matieres =
    [
        new(IdMatiereMaths, "Mathématiques", null),
        new(IdMatiereFrancais, "Français", null),
        new(IdMatiereArchivee, "Latin", null, EstSupprime: true),
    ];

    private static ClasseApiDto Classe(Guid id, string nom, Guid anneeId, bool archivee = false) =>
        new(id, nom, IdNiveau, IdFiliere, anneeId, 40, CycleApi.College, TypeEnseignementApi.General, "Salle 4", archivee);

    private static AffectationEnseignantApiDto Affectation(Guid classeId, Guid matiereId, Guid enseignantId, bool principal = false) =>
        new(Guid.NewGuid(), enseignantId, classeId, matiereId, Annee2526.Id, 2m, 4m, principal);

    // ---------- Choix des deux années ----------

    [Fact]
    public void LAnneeEnCoursEstLaSourceEtLaSuivanteLaCible()
    {
        var (source, cible) = AnneesDeDuplication.Determiner([Annee2627, Annee2425, Annee2526], new DateTime(2026, 1, 15));

        Assert.Equal(Annee2526, source);
        Assert.Equal(Annee2627, cible);
    }

    [Fact]
    public void SansAnneeSuivanteLaCibleEstAbsente()
    {
        var (source, cible) = AnneesDeDuplication.Determiner([Annee2425, Annee2526], new DateTime(2026, 1, 15));

        Assert.Equal(Annee2526, source);
        Assert.Null(cible);
    }

    [Fact]
    public void EntreDeuxAnneesLaDerniereCommenceeEstLaSource()
    {
        // 15 juillet 2026 : 2025-2026 est terminée, 2026-2027 n'a pas commencé.
        var (source, cible) = AnneesDeDuplication.Determiner([Annee2526, Annee2627], new DateTime(2026, 7, 15));

        Assert.Equal(Annee2526, source);
        Assert.Equal(Annee2627, cible);
    }

    [Fact]
    public void UneSeuleAnneeAVenirNAPasDeCible()
    {
        var (source, cible) = AnneesDeDuplication.Determiner([Annee2627], new DateTime(2026, 7, 15));

        Assert.Equal(Annee2627, source);
        Assert.Null(cible);
    }

    [Fact]
    public void LAnneeEnPreparationEstLaCibleMemeSiUneAnneeRouverteExiste()
    {
        // §219 : 2024-2025 rouverte (statut « en cours » forcé) ne doit pas devenir la source.
        var rouverte = Annee2425 with { Rouverte = true };
        var (source, cible) = AnneesDeDuplication.Determiner([rouverte, Annee2526, Annee2627], new DateTime(2026, 1, 15));

        Assert.Equal(Annee2526, source);
        Assert.Equal(Annee2627, cible);
    }

    [Fact]
    public void SansAucuneAnneeIlNYARien()
    {
        var (source, cible) = AnneesDeDuplication.Determiner([], new DateTime(2026, 7, 15));

        Assert.Null(source);
        Assert.Null(cible);
    }

    // ---------- Copie de la structure ----------

    [Fact]
    public async Task LesClassesActivesSontCopieesVersLAnneeCibleAvecLeursAttributs()
    {
        var classes = new FakeClasseRepository();
        var affectations = new FakeAffectationRepository();
        var idA = Guid.NewGuid();
        var idArchivee = Guid.NewGuid();
        var service = new DuplicationStructureAnnee(classes, affectations);

        var resultat = await service.DupliquerAsync(
            Annee2526, Annee2627,
            [Classe(idA, "6ème A", Annee2526.Id), Classe(idArchivee, "6ème B", Annee2526.Id, archivee: true), Classe(Guid.NewGuid(), "5ème A", Annee2425.Id)],
            [], Enseignants, Matieres, Ct);

        var creation = Assert.Single(classes.Creations);
        Assert.Equal("6ème A", creation.Nom);
        Assert.Equal(Annee2627.Id, creation.AnneeScolaireId);
        Assert.Equal(IdNiveau, creation.NiveauClasseId);
        Assert.Equal(IdFiliere, creation.FiliereId);
        Assert.Equal(CycleApi.College, creation.Cycle);
        Assert.Equal(TypeEnseignementApi.General, creation.TypeEnseignement);
        Assert.Equal(40, creation.Capacite);
        Assert.Equal("Salle 4", creation.Salle);
        Assert.Equal(1, resultat.ClassesCopiees);
        Assert.Empty(resultat.Echecs);
    }

    [Fact]
    public async Task LesAffectationsSontCopieesAvecLeDrapeauDeTitulaire()
    {
        var classes = new FakeClasseRepository();
        var affectations = new FakeAffectationRepository();
        var idA = Guid.NewGuid();
        var service = new DuplicationStructureAnnee(classes, affectations);

        var resultat = await service.DupliquerAsync(
            Annee2526, Annee2627,
            [Classe(idA, "6ème A", Annee2526.Id)],
            [Affectation(idA, IdMatiereMaths, IdEnseignantActif, principal: true), Affectation(idA, IdMatiereFrancais, IdEnseignantActif)],
            Enseignants, Matieres, Ct);

        Assert.Equal(2, affectations.Creations.Count);
        Assert.All(affectations.Creations, a => Assert.Equal(Annee2627.Id, a.AnneeScolaireId));
        Assert.All(affectations.Creations, a => Assert.NotEqual(idA, a.ClasseId));
        Assert.True(affectations.Creations.Single(a => a.MatiereId == IdMatiereMaths).ProfesseurPrincipal);
        Assert.False(affectations.Creations.Single(a => a.MatiereId == IdMatiereFrancais).ProfesseurPrincipal);
        Assert.Equal(2, resultat.AffectationsCopiees);
        Assert.Equal(0, resultat.AffectationsNonReprises);
    }

    [Fact]
    public async Task UneMatiereArchiveeOuUnEnseignantInactifNeSontPasReprisEtSontComptes()
    {
        var classes = new FakeClasseRepository();
        var affectations = new FakeAffectationRepository();
        var idA = Guid.NewGuid();
        var service = new DuplicationStructureAnnee(classes, affectations);

        var resultat = await service.DupliquerAsync(
            Annee2526, Annee2627,
            [Classe(idA, "6ème A", Annee2526.Id)],
            [
                Affectation(idA, IdMatiereMaths, IdEnseignantActif),
                Affectation(idA, IdMatiereArchivee, IdEnseignantActif),
                Affectation(idA, IdMatiereFrancais, IdEnseignantInactif),
            ],
            Enseignants, Matieres, Ct);

        Assert.Equal(IdMatiereMaths, Assert.Single(affectations.Creations).MatiereId);
        Assert.Equal(1, resultat.AffectationsCopiees);
        Assert.Equal(2, resultat.AffectationsNonReprises);
    }

    [Fact]
    public async Task UneClasseDejaPresenteDansLAnneeCibleEstIgnoreeSansDoublon()
    {
        var classes = new FakeClasseRepository();
        var affectations = new FakeAffectationRepository();
        var service = new DuplicationStructureAnnee(classes, affectations);

        var resultat = await service.DupliquerAsync(
            Annee2526, Annee2627,
            [
                Classe(Guid.NewGuid(), "6e A", Annee2526.Id), // §237 : même nom que « 6ÈME a », écrit autrement
                Classe(Guid.NewGuid(), "6ème B", Annee2526.Id),
                Classe(Guid.NewGuid(), "  6ÈME a ", Annee2627.Id),
            ],
            [], Enseignants, Matieres, Ct);

        Assert.Equal("6ème B", Assert.Single(classes.Creations).Nom);
        Assert.Equal(1, resultat.ClassesCopiees);
        Assert.Equal(1, resultat.ClassesDejaPresentes);
    }

    [Fact]
    public async Task UneClasseEnEchecEstSignaleeSansBloquerLesAutresNiCopierSesAffectations()
    {
        var classes = new FakeClasseRepository();
        classes.NomsEnEchec.Add("6ème A");
        var affectations = new FakeAffectationRepository();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();
        var service = new DuplicationStructureAnnee(classes, affectations);

        var resultat = await service.DupliquerAsync(
            Annee2526, Annee2627,
            [Classe(idA, "6ème A", Annee2526.Id), Classe(idB, "6ème B", Annee2526.Id)],
            [Affectation(idA, IdMatiereMaths, IdEnseignantActif), Affectation(idB, IdMatiereMaths, IdEnseignantActif)],
            Enseignants, Matieres, Ct);

        Assert.Equal("6ème B", Assert.Single(classes.Creations).Nom);
        Assert.Single(affectations.Creations);
        Assert.Equal(1, resultat.ClassesCopiees);
        Assert.Equal("6ème A : Le niveau de classe est introuvable.", Assert.Single(resultat.Echecs));
    }

    [Fact]
    public async Task UneAffectationEnEchecEstSignaleeEtLaClasseResteCopiee()
    {
        var classes = new FakeClasseRepository();
        var affectations = new FakeAffectationRepository { MatiereEnEchec = IdMatiereFrancais };
        var idA = Guid.NewGuid();
        var service = new DuplicationStructureAnnee(classes, affectations);

        var resultat = await service.DupliquerAsync(
            Annee2526, Annee2627,
            [Classe(idA, "6ème A", Annee2526.Id)],
            [Affectation(idA, IdMatiereMaths, IdEnseignantActif), Affectation(idA, IdMatiereFrancais, IdEnseignantActif)],
            Enseignants, Matieres, Ct);

        Assert.Equal(1, resultat.ClassesCopiees);
        Assert.Equal(1, resultat.AffectationsCopiees);
        Assert.Equal("6ème A (Français) : Cette matière ne peut pas être affectée.", Assert.Single(resultat.Echecs));
    }

    // ---------- Travail 24e : aperçu avant d'écrire, et classes créées gardées pour l'annulation ----------

    [Fact]
    public async Task Travail24_l_apercu_annonce_exactement_ce_que_la_duplication_fera_et_n_ecrit_rien()
    {
        var classeA = Classe(Guid.NewGuid(), "6e A", Annee2526.Id);
        var classeB = Classe(Guid.NewGuid(), "6e B", Annee2526.Id);
        IReadOnlyList<ClasseApiDto> classes = [classeA, classeB, Classe(Guid.NewGuid(), "6E B ", Annee2627.Id)];
        IReadOnlyList<AffectationEnseignantApiDto> affectations =
            [Affectation(classeA.Id, IdMatiereMaths, IdEnseignantActif), Affectation(classeA.Id, IdMatiereFrancais, IdEnseignantInactif)];
        var depotClasses = new FakeClasseRepository();
        var depotAffectations = new FakeAffectationRepository();

        var apercu = DuplicationStructureAnnee.Apercu(Annee2526, Annee2627, classes, affectations, Enseignants, Matieres);
        Assert.Empty(depotClasses.Creations);
        var reel = await new DuplicationStructureAnnee(depotClasses, depotAffectations)
            .DupliquerAsync(Annee2526, Annee2627, classes, affectations, Enseignants, Matieres, Ct);

        Assert.Equal((1, 1, 1, 1), (apercu.ClassesCopiees, apercu.ClassesDejaPresentes, apercu.AffectationsCopiees, apercu.AffectationsNonReprises));
        Assert.Equal((reel.ClassesCopiees, reel.ClassesDejaPresentes, reel.AffectationsCopiees, reel.AffectationsNonReprises),
            (apercu.ClassesCopiees, apercu.ClassesDejaPresentes, apercu.AffectationsCopiees, apercu.AffectationsNonReprises));
        Assert.Single(reel.ClassesCreees!);
    }
}
