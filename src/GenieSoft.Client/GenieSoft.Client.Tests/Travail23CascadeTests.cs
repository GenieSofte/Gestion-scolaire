using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 23 : chaque liste ne propose que ce qui est compatible avec le choix du dessus.</summary>
[Collection("État applicatif statique séquentiel")]
public sealed class Travail23CascadeTests : IDisposable
{
    public void Dispose() => AnneeActive.Reinitialiser();

    private sealed record Option(Guid Id, string Nom);

    // ── 23a : la règle commune ──

    [Fact]
    public void La_liste_garde_le_choix_encore_compatible()
    {
        var a = new Option(Guid.NewGuid(), "A");
        var b = new Option(Guid.NewGuid(), "B");
        var cible = new ObservableCollection<Option>();

        var choix = ListeEnCascade.Remplir(cible, [a, b], o => o.Id == b.Id);

        Assert.Same(b, choix);
        Assert.Equal([a, b], cible);
    }

    [Fact]
    public void Un_choix_devenu_incompatible_est_remis_a_zero()
    {
        var cible = new ObservableCollection<Option>();
        var ancien = Guid.NewGuid();

        var choix = ListeEnCascade.Remplir(cible, [new Option(Guid.NewGuid(), "A"), new Option(Guid.NewGuid(), "B")], o => o.Id == ancien);

        Assert.Null(choix);
    }

    [Fact]
    public void Une_option_unique_est_choisie_d_office()
    {
        var seule = new Option(Guid.NewGuid(), "Seule");

        Assert.Same(seule, ListeEnCascade.Remplir(new ObservableCollection<Option>(), [seule], null));
        Assert.Null(ListeEnCascade.Remplir(new ObservableCollection<Option>(), [], null));
    }

    // ── 23c : matière → enseignant ──

    private static EnseignantApiDto Prof(string nom, params Guid[] matieres) =>
        new(Guid.NewGuid(), nom, "X", Guid.NewGuid(), true, null, null, null, null, null, MatiereIds: matieres);

    [Fact]
    public void Une_matiere_ne_propose_que_les_enseignants_qui_l_ont_dans_leur_fiche()
    {
        var maths = new MatiereApiDto(Guid.NewGuid(), "Mathématiques", "MATH");
        var mathsProf = Prof("Awa", maths.Id);
        var autre = Prof("Ibrahim", Guid.NewGuid());
        var selection = new SelectionMatieresEnseignees();

        selection.Charger([maths], [mathsProf, autre], []);

        Assert.Equal([mathsProf], selection.Lignes.Single().Enseignants);
    }

    [Fact]
    public void Cocher_une_matiere_qui_n_a_qu_un_enseignant_le_choisit_d_office()
    {
        var maths = new MatiereApiDto(Guid.NewGuid(), "Mathématiques", "MATH");
        var mathsProf = Prof("Awa", maths.Id);
        var selection = new SelectionMatieresEnseignees();
        selection.Charger([maths], [mathsProf], []);
        var ligne = selection.Lignes.Single();

        ligne.EstCochee = true;

        Assert.Same(mathsProf, ligne.Enseignant);
    }

    [Fact]
    public void Une_matiere_sans_enseignant_dit_quoi_faire()
    {
        var francais = new MatiereApiDto(Guid.NewGuid(), "Français", "FR");
        var selection = new SelectionMatieresEnseignees();
        selection.Charger([francais], [Prof("Awa", Guid.NewGuid())], []);
        var ligne = selection.Lignes.Single();

        ligne.EstCochee = true;

        Assert.True(ligne.AucunEnseignantVisible);
        Assert.Contains("Aucun enseignant n'enseigne « Français »", ligne.MessageAucunEnseignant);
    }

    [Fact]
    public void Un_enseignant_deja_affecte_sans_la_matiere_reste_et_est_signale()
    {
        var maths = new MatiereApiDto(Guid.NewGuid(), "Mathématiques", "MATH");
        var ancien = Prof("Moussa", Guid.NewGuid());
        var classe = Guid.NewGuid();
        var selection = new SelectionMatieresEnseignees();

        selection.Charger([maths], [ancien], [new AffectationEnseignantApiDto(Guid.NewGuid(), ancien.Id, classe, maths.Id, Guid.NewGuid(), null, null, false)]);
        var ligne = selection.Lignes.Single();

        Assert.Same(ancien, ligne.Enseignant);
        Assert.True(ligne.AAvertissementEnseignant);
    }

    // ── 23d : créneau, classe → matière → enseignant ──

    private sealed class Donnees
    {
        public readonly Guid Annee = Guid.NewGuid();
        public readonly ClasseApiDto SixiemeA;
        public readonly ClasseApiDto SixiemeB;
        public readonly MatiereApiDto Maths = new(Guid.NewGuid(), "Mathématiques", "MATH");
        public readonly MatiereApiDto Francais = new(Guid.NewGuid(), "Français", "FR");
        public readonly MatiereApiDto Anglais = new(Guid.NewGuid(), "Anglais", "ANG");
        public readonly EnseignantApiDto Awa = Prof("Awa");
        public readonly EnseignantApiDto Ibrahim = Prof("Ibrahim");
        public readonly EnseignantApiDto Moussa = Prof("Moussa");
        public readonly List<AffectationEnseignantApiDto> Affectations;
        public readonly List<ClasseApiDto> Classes;

        public Donnees()
        {
            SixiemeA = new ClasseApiDto(Guid.NewGuid(), "6e A", Guid.NewGuid(), null, Annee, null, CycleApi.College, TypeEnseignementApi.General, null);
            SixiemeB = new ClasseApiDto(Guid.NewGuid(), "6e B", Guid.NewGuid(), null, Annee, null, CycleApi.College, TypeEnseignementApi.General, null);
            Classes = [SixiemeA, SixiemeB];
            Affectations =
            [
                Aff(SixiemeA, Maths, Awa), Aff(SixiemeA, Francais, Ibrahim), Aff(SixiemeA, Francais, Moussa),
                Aff(SixiemeB, Anglais, Moussa),
            ];
        }

        public AffectationEnseignantApiDto Aff(ClasseApiDto c, MatiereApiDto m, EnseignantApiDto e) =>
            new(Guid.NewGuid(), e.Id, c.Id, m.Id, c.AnneeScolaireId, null, null, false);
    }

    private sealed class Faux(Donnees d) : IMatiereRepository, IEnseignantRepository, IClasseRepository, IAnneeScolaireRepository, IAffectationEnseignantRepository, ICreneauEdtRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MatiereApiDto>>([d.Maths, d.Francais, d.Anglais]);
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([d.Awa, d.Ibrahim, d.Moussa]);
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>(d.Classes);
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([new AnneeScolaireApiDto(d.Annee, "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(7))]);
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>(d.Affectations);
        public Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct) => Task.FromResult<IReadOnlyList<CreneauEdtApiDto>>([]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid id, ModifierMatiereApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid id, ModifierEnseignantApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid id, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid id, ModifierClasseApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverClasseAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid id, ModifierAnneeScolaireApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAffectationEnseignantAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest r, CancellationToken ct) => Task.FromResult(Guid.NewGuid());
        public Task ModifierCreneauAsync(Guid id, ModifierCreneauApiRequest r, CancellationToken ct) => Task.CompletedTask;
        public Task ArchiverCreneauAsync(Guid id, CancellationToken ct) => Task.CompletedTask;
    }

    private static async Task<CreneauEdtViewModel> CreneauAsync(Donnees d, ClasseApiDto? classe = null, EnseignantApiDto? enseignant = null)
    {
        var f = new Faux(d);
        var vm = new CreneauEdtViewModel([], classe is null ? null : new SujetEdtOption(classe.Id, classe.Nom),
            enseignant is null ? null : new SujetEdtOption(enseignant.Id, enseignant.Prenom), f, f, f, f, f, f);
        for (var i = 0; i < 200 && vm.EstChargement; i++) await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task Sans_classe_matiere_et_enseignant_sont_grises_et_expliques()
    {
        var vm = await CreneauAsync(new Donnees());

        Assert.False(vm.MatiereActive);
        Assert.False(vm.EnseignantActif);
        Assert.Equal("Choisissez d'abord une classe.", vm.AideMatiere);
        Assert.Empty(vm.MatieresDisponibles);
    }

    [Fact]
    public async Task La_classe_ne_propose_que_ses_matieres_affectees()
    {
        var d = new Donnees();
        var vm = await CreneauAsync(d, d.SixiemeA);

        Assert.Equal(["Français", "Mathématiques"], vm.MatieresDisponibles.Select(m => m.Nom));
    }

    [Fact]
    public async Task La_matiere_ne_propose_que_les_enseignants_affectes_et_un_seul_est_choisi_d_office()
    {
        var d = new Donnees();
        var vm = await CreneauAsync(d, d.SixiemeA);

        vm.MatiereSelectionnee = vm.MatieresDisponibles.Single(m => m.Id == d.Francais.Id);
        Assert.Equal(new HashSet<Guid> { d.Ibrahim.Id, d.Moussa.Id }, vm.EnseignantsDisponibles.Select(e => e.Id).ToHashSet());
        Assert.Null(vm.EnseignantSelectionne);

        vm.MatiereSelectionnee = vm.MatieresDisponibles.Single(m => m.Id == d.Maths.Id);
        Assert.Equal(d.Awa.Id, Assert.Single(vm.EnseignantsDisponibles).Id);
        Assert.Equal(d.Awa.Id, vm.EnseignantSelectionne?.Id);
    }

    [Fact]
    public async Task Changer_de_classe_vide_la_matiere_et_l_enseignant_devenus_incompatibles()
    {
        var d = new Donnees();
        var vm = await CreneauAsync(d, d.SixiemeA);
        vm.MatiereSelectionnee = vm.MatieresDisponibles.Single(m => m.Id == d.Maths.Id);

        vm.ClasseSelectionnee = vm.ClassesDisponibles.Single(c => c.Id == d.SixiemeB.Id);

        Assert.Equal(d.Anglais.Id, vm.MatiereSelectionnee?.Id); // seule matière de la 6e B : choisie d'office
        Assert.Equal(d.Moussa.Id, vm.EnseignantSelectionne?.Id);
        Assert.DoesNotContain(vm.MatieresDisponibles, m => m.Id == d.Maths.Id);
    }

    [Fact]
    public async Task Une_classe_sans_affectation_dit_quoi_faire()
    {
        var d = new Donnees();
        d.Affectations.Clear();
        var vm = await CreneauAsync(d, d.SixiemeA);

        Assert.Empty(vm.MatieresDisponibles);
        Assert.Contains("Aucune matière n'est affectée à 6e A", vm.AideMatiere);
    }

    [Fact]
    public async Task Ouvert_depuis_un_enseignant_seules_ses_classes_et_ses_matieres_sont_proposees()
    {
        var d = new Donnees();
        var vm = await CreneauAsync(d, enseignant: d.Moussa);

        Assert.Equal(["6e A", "6e B"], vm.ClassesDisponibles.Select(c => c.Nom));
        vm.ClasseSelectionnee = vm.ClassesDisponibles.Single(c => c.Id == d.SixiemeA.Id);
        Assert.Equal(d.Francais.Id, Assert.Single(vm.MatieresDisponibles).Id);
        Assert.Equal(d.Moussa.Id, vm.EnseignantSelectionne?.Id);
    }

    // ── 23e : année → classe ──

    [Fact]
    public void Seules_les_classes_de_l_annee_affichee_sont_proposees()
    {
        var cetteAnnee = new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(7));
        var anneePassee = new AnneeScolaireApiDto(Guid.NewGuid(), "2025-2026", DateTime.Today.AddMonths(-14), DateTime.Today.AddMonths(-5), "Cloturee");
        AnneeActive.Definir([cetteAnnee, anneePassee], DateTime.Today);
        ClasseApiDto Classe(string nom, AnneeScolaireApiDto a, bool archivee = false) =>
            new(Guid.NewGuid(), nom, Guid.NewGuid(), null, a.Id, null, CycleApi.College, TypeEnseignementApi.General, null, archivee);

        var classes = ListeEnCascade.ClassesDeLAnneeAffichee([Classe("3e A", anneePassee), Classe("3e A", cetteAnnee), Classe("4e A", cetteAnnee, archivee: true)]).ToList();

        Assert.Equal(cetteAnnee.Id, Assert.Single(classes).AnneeScolaireId);
        Assert.Contains("2026-2027", ListeEnCascade.MessageAucuneClasse(0));
        Assert.Null(ListeEnCascade.MessageAucuneClasse(1));
    }

    /// <summary>Bug du 2026-12-22 (Travail 24c) : après « Préparer 2027-2028 », « Nouveau créneau » proposait deux « 6e A ».</summary>
    [Fact]
    public async Task Un_nouveau_creneau_ne_propose_pas_la_classe_preparee_pour_l_annee_suivante()
    {
        var d = new Donnees();
        var preparee = new AnneeScolaireApiDto(Guid.NewGuid(), "2027-2028", DateTime.Today.AddMonths(10), DateTime.Today.AddMonths(19), "EnPreparation");
        AnneeActive.Definir([new AnneeScolaireApiDto(d.Annee, "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(7)), preparee], DateTime.Today);
        d.Classes.Add(d.SixiemeA with { Id = Guid.NewGuid(), AnneeScolaireId = preparee.Id });

        var vm = await CreneauAsync(d);

        Assert.Equal([d.SixiemeA.Id, d.SixiemeB.Id], vm.ClassesDisponibles.Select(c => c.Id));
    }

    // ── 23f : type de frais → classe ──

    private sealed class FauxFrais(IReadOnlyList<ChoixFrais> classes, IReadOnlySet<Guid> concernees) : IServiceFraisFacultatifs
    {
        public Task<(IReadOnlyList<ChoixFrais> Types, IReadOnlyList<ChoixFrais> Classes)> ChargerAsync(CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<ChoixFrais>, IReadOnlyList<ChoixFrais>)>(([new ChoixFrais(Guid.NewGuid(), "Transport"), new ChoixFrais(Guid.NewGuid(), "Cantine")], classes));
        public Task<IReadOnlySet<Guid>> ClassesConcerneesAsync(Guid t, CancellationToken ct) => Task.FromResult(concernees);
        public Task<ApercuFraisFacultatif> ApercuAsync(Guid t, IReadOnlyCollection<Guid>? e, Guid? c, CancellationToken ct) => Task.FromResult(new ApercuFraisFacultatif(1, 0, 1000m));
        public Task<ApercuFraisFacultatif> AppliquerAsync(Guid t, IReadOnlyCollection<Guid>? e, Guid? c, CancellationToken ct) => Task.FromResult(new ApercuFraisFacultatif(1, 0, 1000m));
    }

    [Fact]
    public async Task Un_frais_ne_propose_que_les_classes_qui_ont_un_tarif()
    {
        using var session = new SessionDeTest();
        var avec = new ChoixFrais(Guid.NewGuid(), "6e A");
        var sans = new ChoixFrais(Guid.NewGuid(), "6e B");
        var vm = new AjouterFraisFacultatifViewModel(new FauxFrais([avec, sans], new HashSet<Guid> { avec.Id }), null, null);
        await vm.ChargerAsync();
        vm.ClasseChoisie = sans;

        vm.TypeChoisi = vm.Types[0];
        for (var i = 0; i < 100 && vm.Classes.Contains(sans); i++) await Task.Delay(10);

        Assert.Equal([AjouterFraisFacultatifViewModel.TouteEcole.Id, avec.Id], vm.Classes.Select(c => c.Id));
        Assert.Equal(AjouterFraisFacultatifViewModel.TouteEcole.Id, vm.ClasseChoisie?.Id); // la 6e B, devenue incompatible, est remise à zéro
    }

    [Fact]
    public async Task Un_frais_sans_aucun_tarif_dit_quoi_faire()
    {
        using var session = new SessionDeTest();
        var vm = new AjouterFraisFacultatifViewModel(new FauxFrais([new ChoixFrais(Guid.NewGuid(), "6e A")], new HashSet<Guid>()), null, null);
        await vm.ChargerAsync();

        vm.TypeChoisi = vm.Types[0];
        for (var i = 0; i < 100 && vm.AideClasse is null; i++) await Task.Delay(10);

        Assert.Contains("Aucune classe n'a de tarif pour « Transport »", vm.AideClasse);
    }

    private sealed class SessionDeTest : IDisposable
    {
        public SessionDeTest() => SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.FraisParametrer]);
        public void Dispose() => SessionUtilisateur.Fermer();
    }
}
