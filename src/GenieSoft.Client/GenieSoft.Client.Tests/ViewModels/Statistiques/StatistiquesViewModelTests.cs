using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Statistiques;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Statistiques;

public class StatistiquesViewModelTests
{
    private sealed class ServiceElevesDeTest : IEleveRepository
    {
        private readonly IReadOnlyList<EleveApiDto> _eleves;
        public ServiceElevesDeTest(IReadOnlyList<EleveApiDto> eleves) => _eleves = eleves;
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult(_eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ServiceClassesDeTest : IClasseRepository
    {
        private readonly IReadOnlyList<ClasseApiDto> _classes;
        public ServiceClassesDeTest(IReadOnlyList<ClasseApiDto> classes) => _classes = classes;
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(_classes);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ServiceInscriptionsDeTest : IInscriptionRepository
    {
        private readonly IReadOnlyList<InscriptionApiDto> _inscriptions;
        public ServiceInscriptionsDeTest(IReadOnlyList<InscriptionApiDto> inscriptions) => _inscriptions = inscriptions;
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult(_inscriptions);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ServiceAnneesScolairesDeTest : IAnneeScolaireRepository
    {
        private readonly IReadOnlyList<AnneeScolaireApiDto> _annees;
        public ServiceAnneesScolairesDeTest(IReadOnlyList<AnneeScolaireApiDto> annees) => _annees = annees;
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult(_annees);
    }

    /// <summary>Un jeu de données minimal mais réaliste : 1 année scolaire,
    /// 2 classes (une Collège, une Lycée), 4 élèves inscrits (2 par classe),
    /// sexes/dates de naissance variés dont un élève sans sexe renseigné.</summary>
    private static (Guid AnneeId, Guid ClasseCollegeId, Guid ClasseLyceeId, StatistiquesViewModel Vm) CreerViewModelDeTest()
    {
        var anneeId = Guid.NewGuid();
        var classeCollegeId = Guid.NewGuid();
        var classeLyceeId = Guid.NewGuid();
        var maintenant = DateTime.Today;

        var annees = new List<AnneeScolaireApiDto> { new(anneeId, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)) };
        var classes = new List<ClasseApiDto>
        {
            new(classeCollegeId, "6ème A", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General),
            new(classeLyceeId, "2nde A", Guid.NewGuid(), null, anneeId, null, CycleApi.Lycee, TypeEnseignementApi.General),
        };

        var eleve1 = Guid.NewGuid();
        var eleve2 = Guid.NewGuid();
        var eleve3 = Guid.NewGuid();
        var eleve4 = Guid.NewGuid();
        var eleves = new List<EleveApiDto>
        {
            new(eleve1, "M-0001", "A", "A", Guid.NewGuid(), true, maintenant.AddYears(-12), "Masculin"),
            new(eleve2, "M-0002", "B", "B", Guid.NewGuid(), true, maintenant.AddYears(-13), "Féminin"),
            new(eleve3, "M-0003", "C", "C", Guid.NewGuid(), true, maintenant.AddYears(-16), "Masculin"),
            new(eleve4, "M-0004", "D", "D", Guid.NewGuid(), true, maintenant.AddYears(-17), null),
        };
        var inscriptions = new List<InscriptionApiDto>
        {
            new(Guid.NewGuid(), eleve1, anneeId, classeCollegeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), eleve2, anneeId, classeCollegeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), eleve3, anneeId, classeLyceeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            new(Guid.NewGuid(), eleve4, anneeId, classeLyceeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };

        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);

        var vm = new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));

        return (anneeId, classeCollegeId, classeLyceeId, vm);
    }

    [Fact]
    public async Task Chargement_initial_calcule_l_effectif_total_sur_tous_les_eleves_filtres()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50); // laisse le constructeur terminer son chargement asynchrone fire-and-forget

        Assert.Equal(4, vm.EffectifTotal);
    }

    [Fact]
    public async Task Repartition_par_sexe_exclut_les_eleves_sans_sexe_renseigne()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        // 3 élèves ont un sexe renseigné (2 Masculin, 1 Féminin) sur les 4 filtrés — le 4e (sexe null) est exclu du calcul.
        Assert.Equal(2, vm.NombreGarcons);
        Assert.Equal(1, vm.NombreFilles);
    }

    [Fact]
    public async Task Repartition_affiche_pourcentages_qui_somment_100_et_effectifs()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        // 1 fille, 2 garçons : 33 % arrondi, garçons = 100 - 33 = 67.
        Assert.Equal("33 % · 67 %", vm.RepartitionPourcentages);
        Assert.Equal("1 fille · 2 garçons · 1 non renseigné", vm.RepartitionEffectifs);
        Assert.Equal("67 %", vm.PourcentageGarconsCentre);
    }

    [Fact]
    public async Task Repartition_sans_sexe_connu_affiche_un_tiret()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        vm.CycleIndex = 3; // Lycée : 1 garçon + 1 élève sans sexe
        vm.SexeIndex = 1;  // Filles -> population vide, total sexes connus = 0

        Assert.Equal("—", vm.RepartitionPourcentages);
        Assert.Equal("0 filles · 0 garçons", vm.RepartitionEffectifs);
        Assert.Equal("—", vm.PourcentageGarconsCentre);
    }

    [Fact]
    public async Task Repartition_filtre_filles_donne_100_et_0()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        vm.SexeIndex = 1;

        Assert.Equal("100 % · 0 %", vm.RepartitionPourcentages);
        Assert.Equal("1 fille · 0 garçons", vm.RepartitionEffectifs);
        Assert.Equal("0 %", vm.PourcentageGarconsCentre);
    }

    [Fact]
    public async Task Repartition_change_apres_un_changement_de_filtre()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);
        var avant = (vm.RepartitionPourcentages, vm.RepartitionEffectifs, vm.PourcentageGarconsCentre);

        vm.SexeIndex = 2; // Garçons

        Assert.Equal(("33 % · 67 %", "1 fille · 2 garçons · 1 non renseigné", "67 %"), avant);
        Assert.Equal("0 % · 100 %", vm.RepartitionPourcentages);
        Assert.Equal("0 filles · 2 garçons", vm.RepartitionEffectifs);
        Assert.Equal("100 %", vm.PourcentageGarconsCentre);
    }

    [Fact]
    public async Task Filtrer_par_cycle_lycee_ne_garde_que_les_eleves_de_2nde()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        vm.CycleIndex = 3; // "Lycée"

        Assert.Equal(2, vm.EffectifTotal);
    }

    /// <summary>Jeu à 3 classes : 6ème A (1 garçon + 1 fille), 6ème B (1 fille), 2nde A (1 garçon).</summary>
    private static StatistiquesViewModel CreerViewModelSexes()
    {
        var anneeId = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var l = Guid.NewGuid();
        var today = DateTime.Today;
        var annees = new List<AnneeScolaireApiDto> { new(anneeId, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)) };
        var classes = new List<ClasseApiDto>
        {
            new(a, "6ème A", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General),
            new(b, "6ème B", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General),
            new(l, "2nde A", Guid.NewGuid(), null, anneeId, null, CycleApi.Lycee, TypeEnseignementApi.General),
        };
        var e1 = Guid.NewGuid(); var e2 = Guid.NewGuid(); var e3 = Guid.NewGuid(); var e4 = Guid.NewGuid();
        var eleves = new List<EleveApiDto>
        {
            new(e1, "M-1", "A", "A", Guid.NewGuid(), true, today.AddYears(-12), "Masculin"),
            new(e2, "M-2", "B", "B", Guid.NewGuid(), true, today.AddYears(-12), "Féminin"),
            new(e3, "M-3", "C", "C", Guid.NewGuid(), true, today.AddYears(-12), "Féminin"),
            new(e4, "M-4", "D", "D", Guid.NewGuid(), true, today.AddYears(-16), "Masculin"),
        };
        InscriptionApiDto Ins(Guid e, Guid c) => new(Guid.NewGuid(), e, anneeId, c, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var inscriptions = new List<InscriptionApiDto> { Ins(e1, a), Ins(e2, a), Ins(e3, b), Ins(e4, l) };

        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);
        return new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));
    }

    [Fact]
    public async Task Effectif_par_classe_utilise_le_pourcentage_du_maximum_de_la_liste()
    {
        var vm = CreerViewModelSexes();
        await Task.Delay(50);

        // Collège : 6ème A = 2, 6ème B = 1 ; trié par effectif décroissant.
        Assert.Equal(2, vm.EffectifClasseCollege.Count);
        Assert.Equal("6ème A", vm.EffectifClasseCollege[0].Libelle);
        Assert.Equal("2", vm.EffectifClasseCollege[0].Valeur);
        Assert.Equal(100, vm.EffectifClasseCollege[0].Pourcentage);
        Assert.Equal("6ème B", vm.EffectifClasseCollege[1].Libelle);
        Assert.Equal("1", vm.EffectifClasseCollege[1].Valeur);
        Assert.Equal(50, vm.EffectifClasseCollege[1].Pourcentage);
    }

    [Fact]
    public async Task Filtre_filles_ne_compte_plus_la_classe_sans_fille_et_l_affiche_avec_un_effectif_de_zero()
    {
        var vm = CreerViewModelSexes();
        await Task.Delay(50);
        Assert.Equal(3, vm.NombreClasses);

        vm.SexeIndex = 1; // Filles

        Assert.Equal(2, vm.EffectifTotal);
        Assert.Equal(2, vm.NombreClasses); // 2nde A (aucune fille) ne compte plus
        // La classe sans fille reste LISTÉE, avec un effectif de 0 (non omise).
        var lycee = Assert.Single(vm.EffectifClasseLycee);
        Assert.Equal("2nde A", lycee.Libelle);
        Assert.Equal("0", lycee.Valeur);
        Assert.Equal(0, lycee.Pourcentage);
        Assert.Equal("1", vm.EffectifClasseCollege.Single(l => l.Libelle == "6ème A").Valeur);
    }

    [Fact]
    public async Task Filtre_garcons_ne_compte_plus_la_classe_sans_garcon_et_l_affiche_avec_un_effectif_de_zero()
    {
        var vm = CreerViewModelSexes();
        await Task.Delay(50);

        vm.SexeIndex = 2; // Garçons

        Assert.Equal(2, vm.EffectifTotal);
        Assert.Equal(2, vm.NombreClasses); // 6ème B (aucun garçon) ne compte plus
        var ligneB = vm.EffectifClasseCollege.Single(l => l.Libelle == "6ème B");
        Assert.Equal("0", ligneB.Valeur);
        Assert.Equal(0, ligneB.Pourcentage);
        Assert.Equal(100, vm.EffectifClasseCollege.Single(l => l.Libelle == "6ème A").Pourcentage);
    }

    [Fact]
    public async Task Effectif_par_age_est_un_pourcentage_du_total_filtre()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        // Âges 12, 13, 16, 17 : 1 élève sur 4 par tranche concernée -> 25 %.
        var tranche = vm.EffectifParAge.Single(l => l.Libelle == "11-12 ans");
        Assert.Equal("1", tranche.Valeur);
        Assert.Equal(25, tranche.Pourcentage);
        Assert.Equal(0, vm.EffectifParAge.Single(l => l.Libelle == "19 ans +").Pourcentage);
    }

    [Fact]
    public async Task Effectif_par_age_ne_compte_pas_l_annee_en_cours_si_l_anniversaire_n_est_pas_atteint()
    {
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        // Né il y a 15 ans + 3 jours : anniversaire dans 3 jours -> 14 ans révolus ("13-14 ans", pas "15-16 ans").
        var naissance = DateTime.Today.AddYears(-15).AddDays(3);

        var annees = new List<AnneeScolaireApiDto> { new(anneeId, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)) };
        var classes = new List<ClasseApiDto> { new(classeId, "6ème A", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General) };
        var eleves = new List<EleveApiDto> { new(eleveId, "M-0001", "A", "A", Guid.NewGuid(), true, naissance, "Masculin") };
        var inscriptions = new List<InscriptionApiDto>
        {
            new(Guid.NewGuid(), eleveId, anneeId, classeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };

        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);
        var vm = new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));
        await Task.Delay(50);

        Assert.Equal("1", vm.EffectifParAge.Single(l => l.Libelle == "13-14 ans").Valeur);
        Assert.Equal("0", vm.EffectifParAge.Single(l => l.Libelle == "15-16 ans").Valeur);
    }

    [Fact]
    public async Task Annee_index_negatif_apres_chargement_ne_leve_pas_d_exception()
    {
        var (_, _, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        var ex = Record.Exception(() => vm.AnneeIndex = -1);

        Assert.Null(ex);
    }

    [Fact]
    public async Task Effectif_par_age_place_un_eleve_dont_c_est_l_anniversaire_aujourd_hui_dans_la_bonne_tranche()
    {
        var etablissementId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var aujourdHui = DateTime.Today;

        var annees = new List<AnneeScolaireApiDto> { new(anneeId, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 6, 30)) };
        var classes = new List<ClasseApiDto> { new(classeId, "6ème A", Guid.NewGuid(), null, anneeId, null, CycleApi.College, TypeEnseignementApi.General) };
        // Anniversaire EXACTEMENT aujourd'hui : 13 ans tout juste, doit tomber dans "13-14 ans", pas "11-12 ans" (limite basse de la tranche suivante, pas un arrondi approximatif).
        var eleves = new List<EleveApiDto> { new(eleveId, "M-0001", "A", "A", Guid.NewGuid(), true, aujourdHui.AddYears(-13), "Masculin") };
        var inscriptions = new List<InscriptionApiDto>
        {
            new(Guid.NewGuid(), eleveId, anneeId, classeId, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
        };

        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);
        var vm = new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));
        await Task.Delay(50);

        var trancheAttendue = vm.EffectifParAge.Single(l => l.Libelle == "13-14 ans");
        Assert.Equal("1", trancheAttendue.Valeur);
        var trancheInferieure = vm.EffectifParAge.Single(l => l.Libelle == "11-12 ans");
        Assert.Equal("0", trancheInferieure.Valeur);
    }

    [Fact]
    public async Task Selectionner_toutes_les_classes_apres_une_classe_precise_reintegre_tout_le_monde()
    {
        var (_, classeCollegeId, _, vm) = CreerViewModelDeTest();
        await Task.Delay(50);

        vm.ClasseIndex = 1; // 1ère entrée après "Toutes les classes" (index 0)
        Assert.Equal(2, vm.EffectifTotal);

        vm.ClasseIndex = 0; // "Toutes les classes"
        Assert.Equal(4, vm.EffectifTotal);
    }

    // ---------- Correctifs de la revue finale (élèves distincts, Primaire, sexe tolérant, Année) ----------

    private static StatistiquesViewModel Construire(
        List<AnneeScolaireApiDto> annees, List<ClasseApiDto> classes, List<EleveApiDto> eleves, List<InscriptionApiDto> inscriptions)
    {
        SessionUtilisateur.Ouvrir("jeton-de-test", Guid.NewGuid(), "Utilisateur de Test", []);
        return new StatistiquesViewModel(
            new ServiceElevesDeTest(eleves), new ServiceClassesDeTest(classes),
            new ServiceInscriptionsDeTest(inscriptions), new ServiceAnneesScolairesDeTest(annees));
    }

    private static ClasseApiDto Classe(Guid id, string nom, Guid anneeId, CycleApi cycle)
        => new(id, nom, Guid.NewGuid(), null, anneeId, null, cycle, TypeEnseignementApi.General);

    private static EleveApiDto Eleve(int ageAns, string? sexe)
        => new(Guid.NewGuid(), "M-" + Guid.NewGuid().ToString("N")[..6], "X", "X", Guid.NewGuid(), true, DateTime.Today.AddYears(-ageAns), sexe);

    private static InscriptionApiDto Inscription(Guid eleveId, Guid anneeId, Guid classeId, TypeInscriptionApi type = TypeInscriptionApi.Nouvelle)
        => new(Guid.NewGuid(), eleveId, anneeId, classeId, type, StatutInscriptionApi.Definitive);

    private static AnneeScolaireApiDto Annee(Guid id, string libelle, int anneeDebut)
        => new(id, libelle, new DateTime(anneeDebut, 9, 1), new DateTime(anneeDebut + 1, 6, 30));

    private static int SommeTranches(StatistiquesViewModel vm) => vm.EffectifParAge.Sum(l => int.Parse(l.Valeur));

    [Fact]
    public async Task Un_eleve_inscrit_deux_fois_la_meme_annee_n_est_compte_qu_une_fois()
    {
        var anneeId = Guid.NewGuid();
        var classeA = Guid.NewGuid();
        var classeB = Guid.NewGuid();
        var e1 = Eleve(12, "Masculin");
        var e2 = Eleve(13, "Féminin");
        var e3 = Eleve(16, "Masculin");
        var e4 = Eleve(17, "Féminin"); // transféré de 6ème A vers 6ème B en cours d'année
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)],
            [Classe(classeA, "6ème A", anneeId, CycleApi.College), Classe(classeB, "6ème B", anneeId, CycleApi.College)],
            [e1, e2, e3, e4],
            [Inscription(e1.Id, anneeId, classeA), Inscription(e2.Id, anneeId, classeA), Inscription(e3.Id, anneeId, classeB),
             Inscription(e4.Id, anneeId, classeA), Inscription(e4.Id, anneeId, classeB, TypeInscriptionApi.Transfert)]);
        await Task.Delay(50);

        Assert.Equal(4, vm.EffectifTotal);
        Assert.Equal(2, vm.NombreFilles);
        Assert.Equal(2, vm.NombreGarcons);
        Assert.Equal(4, SommeTranches(vm));
        // Par classe, en revanche, chaque inscription compte : 6ème A = 3 (e1, e2, e4), 6ème B = 2 (e3, e4).
        Assert.Equal("3", vm.EffectifClasseCollege.Single(l => l.Libelle == "6ème A").Valeur);
        Assert.Equal("2", vm.EffectifClasseCollege.Single(l => l.Libelle == "6ème B").Valeur);
    }

    [Fact]
    public async Task Le_sexe_est_classe_sans_tenir_compte_de_la_casse_des_espaces_des_accents_ni_des_initiales()
    {
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleves = new List<EleveApiDto>
        {
            Eleve(12, "F"), Eleve(12, "  Féminin "), Eleve(12, "FEMININ"),
            Eleve(12, "masculin"), Eleve(12, "M"),
        };
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)], [Classe(classeId, "6ème A", anneeId, CycleApi.College)], eleves,
            [.. eleves.Select(e => Inscription(e.Id, anneeId, classeId))]);
        await Task.Delay(50);

        Assert.Equal(5, vm.EffectifTotal);
        Assert.Equal(3, vm.NombreFilles);
        Assert.Equal(2, vm.NombreGarcons);
        Assert.Equal(0, vm.NombreSexeInconnu);
        Assert.Equal("3 filles · 2 garçons", vm.RepartitionEffectifs);
    }

    [Fact]
    public async Task Un_sexe_inconnu_est_compte_dans_le_total_exclu_de_la_repartition_et_signale()
    {
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleves = new List<EleveApiDto> { Eleve(12, "?"), Eleve(12, null), Eleve(12, "  "), Eleve(12, "Féminin") };
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)], [Classe(classeId, "6ème A", anneeId, CycleApi.College)], eleves,
            [.. eleves.Select(e => Inscription(e.Id, anneeId, classeId))]);
        await Task.Delay(50);

        Assert.Equal(4, vm.EffectifTotal);
        Assert.Equal(1, vm.NombreFilles);
        Assert.Equal(0, vm.NombreGarcons);
        Assert.Equal(3, vm.NombreSexeInconnu);
        Assert.Equal("1 fille · 0 garçons · 3 non renseignés", vm.RepartitionEffectifs);
        Assert.Equal("100 % · 0 %", vm.RepartitionPourcentages); // calculé sur les seuls sexes connus
    }

    [Fact]
    public async Task Le_filtre_sexe_reconnait_les_variantes_et_ecarte_les_sexes_inconnus()
    {
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleves = new List<EleveApiDto> { Eleve(12, "F"), Eleve(12, "féminin"), Eleve(12, "Masculin"), Eleve(12, "m"), Eleve(12, "?"), Eleve(12, null) };
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)], [Classe(classeId, "6ème A", anneeId, CycleApi.College)], eleves,
            [.. eleves.Select(e => Inscription(e.Id, anneeId, classeId))]);
        await Task.Delay(50);
        Assert.Equal(6, vm.EffectifTotal);

        vm.SexeIndex = 1; // Filles
        Assert.Equal(2, vm.EffectifTotal);

        vm.SexeIndex = 2; // Garçons
        Assert.Equal(2, vm.EffectifTotal);
    }

    [Fact]
    public async Task Repartition_effectifs_s_accorde_au_singulier_et_au_pluriel()
    {
        var anneeId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var eleves = new List<EleveApiDto> { Eleve(12, "Féminin"), Eleve(12, "Féminin"), Eleve(12, "Masculin") };
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)], [Classe(classeId, "6ème A", anneeId, CycleApi.College)], eleves,
            [.. eleves.Select(e => Inscription(e.Id, anneeId, classeId))]);
        await Task.Delay(50);

        Assert.Equal("2 filles · 1 garçon", vm.RepartitionEffectifs);
    }

    [Fact]
    public async Task Filtrer_par_cycle_primaire_montre_les_eleves_de_primaire_dans_l_effectif_les_ages_et_les_classes()
    {
        var anneeId = Guid.NewGuid();
        var cp = Guid.NewGuid();
        var college = Guid.NewGuid();
        var lycee = Guid.NewGuid();
        var p1 = Eleve(7, "Masculin");
        var p2 = Eleve(9, "Féminin");
        var c1 = Eleve(13, "Masculin");
        var l1 = Eleve(17, "Féminin");
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)],
            [Classe(cp, "CP", anneeId, CycleApi.Primaire), Classe(college, "6ème A", anneeId, CycleApi.College), Classe(lycee, "2nde A", anneeId, CycleApi.Lycee)],
            [p1, p2, c1, l1],
            [Inscription(p1.Id, anneeId, cp), Inscription(p2.Id, anneeId, cp), Inscription(c1.Id, anneeId, college), Inscription(l1.Id, anneeId, lycee)]);
        await Task.Delay(50);

        // Sans filtre de cycle : tous comptés, les tranches réconcilient avec le total, le groupe Primaire est visible.
        Assert.Equal(4, vm.EffectifTotal);
        Assert.Equal(4, SommeTranches(vm));
        Assert.True(vm.GroupePrimaireVisible);

        vm.CycleIndex = 1; // Primaire

        Assert.Equal(2, vm.EffectifTotal);
        Assert.Equal(1, vm.NombreClasses);
        Assert.Equal("2", vm.EffectifParAge.Single(l => l.Libelle == "< 11 ans").Valeur);
        Assert.Equal(2, SommeTranches(vm));
        var ligne = Assert.Single(vm.EffectifClassePrimaire);
        Assert.Equal("CP", ligne.Libelle);
        Assert.Equal("2", ligne.Valeur);
        Assert.Empty(vm.EffectifClasseCollege);
        Assert.Empty(vm.EffectifClasseLycee);
        Assert.True(vm.GroupePrimaireVisible);
        Assert.Equal(["Toutes les classes", "CP"], vm.ClassesLibelles);

        vm.CycleIndex = 2; // Collège : le groupe Primaire disparaît
        Assert.False(vm.GroupePrimaireVisible);
        Assert.Empty(vm.EffectifClassePrimaire);
        Assert.Equal(1, vm.EffectifTotal);
    }

    [Fact]
    public async Task Selectionner_une_classe_de_primaire_donne_un_effectif_coherent_avec_les_listes()
    {
        var anneeId = Guid.NewGuid();
        var cp = Guid.NewGuid();
        var p1 = Eleve(8, "Féminin");
        var vm = Construire(
            [Annee(anneeId, "2026-2027", 2026)], [Classe(cp, "CP", anneeId, CycleApi.Primaire)], [p1],
            [Inscription(p1.Id, anneeId, cp)]);
        await Task.Delay(50);

        vm.ClasseIndex = 1;

        Assert.Equal(1, vm.EffectifTotal);
        Assert.Equal(1, SommeTranches(vm));
        Assert.Equal("1", Assert.Single(vm.EffectifClassePrimaire).Valeur);
    }

    [Fact]
    public async Task Le_filtre_annee_selectionne_la_plus_recente_par_defaut_et_les_classe_du_plus_recent_au_plus_ancien()
    {
        var ancienneId = Guid.NewGuid();
        var recenteId = Guid.NewGuid();
        var classeAncienne = Guid.NewGuid();
        var classeRecente = Guid.NewGuid();
        var eleves = new List<EleveApiDto> { Eleve(12, "Masculin"), Eleve(12, "Féminin"), Eleve(13, "Féminin") };
        var vm = Construire(
            // Volontairement fournies de la plus ancienne à la plus récente : l'ordre d'entrée ne doit pas compter.
            [Annee(ancienneId, "2025-2026", 2025), Annee(recenteId, "2026-2027", 2026)],
            [Classe(classeAncienne, "6ème A", ancienneId, CycleApi.College), Classe(classeRecente, "5ème A", recenteId, CycleApi.College)],
            eleves,
            [Inscription(eleves[0].Id, ancienneId, classeAncienne), Inscription(eleves[1].Id, recenteId, classeRecente), Inscription(eleves[2].Id, recenteId, classeRecente)]);
        await Task.Delay(50);

        Assert.Equal(["2026-2027", "2025-2026"], vm.AnneesLibelles);
        Assert.Equal(0, vm.AnneeIndex);
        Assert.Equal(2, vm.EffectifTotal); // la plus récente : 2 élèves
        Assert.Equal(["Toutes les classes", "5ème A"], vm.ClassesLibelles);

        vm.ClasseIndex = 1;
        vm.AnneeIndex = 1; // 2025-2026 : 1 élève, et le filtre Classe est remis à "Toutes les classes"

        Assert.Equal(1, vm.EffectifTotal);
        Assert.Equal(0, vm.ClasseIndex);
        Assert.Equal(["Toutes les classes", "6ème A"], vm.ClassesLibelles);
    }
}
