using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Niveaux et filières » de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : niveaux groupés par cycle, seuls les
/// cycles activés acceptent un niveau, unicité sans casse ni accents, examen associé dès la création, archivage refusé chiffres à
/// l'appui, filières visibles avec l'enseignement professionnel.</summary>
[Collection("État applicatif statique séquentiel")]
public class NiveauxFilieresViewModelTests : IDisposable
{
    public NiveauxFilieresViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed record Contexte(
        NiveauxFilieresViewModel Vm, FauxNiveaux Niveaux, FauxCycles Cycles, FauxTypesFilieres Types, FauxFilieres Filieres,
        FauxDependants Dependants, FauxServiceModal Modal, ParametresStructureViewModel Structure);

    private static async Task<Contexte> CreerAsync(Action<FauxNiveaux, FauxCycles, FauxTypesFilieres, FauxFilieres, FauxTypesEnseignement>? preparer = null)
    {
        var niveaux = new FauxNiveaux();
        var cycles = new FauxCycles();
        var types = new FauxTypesFilieres();
        var filieres = new FauxFilieres();
        var typesEnseignement = new FauxTypesEnseignement();
        preparer?.Invoke(niveaux, cycles, types, filieres, typesEnseignement);

        var structure = new ParametresStructureViewModel(new FauxEtablissement(), typesEnseignement, cycles, new FauxReverification(), new FauxServiceModal());
        await structure.ChargerAsync();

        var dependants = new FauxDependants();
        var modal = new FauxServiceModal();
        var vm = new NiveauxFilieresViewModel(niveaux, cycles, types, filieres, structure, dependants, modal);
        await vm.ChargerAsync();
        return new Contexte(vm, niveaux, cycles, types, filieres, dependants, modal, structure);
    }

    private static NiveauClasseApiDto Niveau(string nom, CycleApi cycle, TypeExamenApi? examen = null) => new(Guid.NewGuid(), nom, cycle, examen);

    // ---------- Chargement et groupes ----------

    [Fact]
    public async Task Les_niveaux_sont_groupes_par_cycle_dans_l_ordre_d_affichage_et_gardent_leur_ordre_de_creation()
    {
        var c = await CreerAsync((n, cy, _, _, _) =>
        {
            cy.Preactiver(CycleApi.Primaire);
            cy.Preactiver(CycleApi.College);
            n.Niveaux.Add(Niveau("CM2", CycleApi.Primaire));
            n.Niveaux.Add(Niveau("CE1", CycleApi.Primaire));
            n.Niveaux.Add(Niveau("6ème", CycleApi.College, TypeExamenApi.Bepc));
        });

        Assert.Equal(["Jardin d'enfants", "Primaire", "Collège", "Lycée"], c.Vm.Cycles.Select(g => g.Libelle));
        Assert.Equal(["CM2", "CE1"], c.Vm.Cycles[1].Niveaux.Select(n => n.Nom)); // ordre de création, pas alphabétique
        Assert.Equal("2 niveaux", c.Vm.Cycles[1].Resume);
        Assert.Equal("Aucun niveau", c.Vm.Cycles[0].Resume);
        Assert.True(c.Vm.Cycles[0].EstVide);
        Assert.Equal("BEPC", c.Vm.Cycles[2].Niveaux[0].ExamenTexte);
        Assert.True(c.Vm.Cycles[2].Niveaux[0].ASonExamen);
    }

    [Fact]
    public async Task Les_boutons_Ajouter_sont_reactives_a_la_fin_du_chargement()
    {
        var cycles = new FauxCycles();
        cycles.Preactiver(CycleApi.College);
        var structure = new ParametresStructureViewModel(new FauxEtablissement(), new FauxTypesEnseignement(), cycles, new FauxReverification(), new FauxServiceModal());
        await structure.ChargerAsync();
        var vm = new NiveauxFilieresViewModel(new FauxNiveaux(), cycles, new FauxTypesFilieres(), new FauxFilieres(), structure, new FauxDependants(), new FauxServiceModal());
        var avis = new List<string?>();
        vm.PropertyChanged += (_, e) => avis.Add(e.PropertyName);

        await vm.ChargerAsync();

        // Un bouton lié à ces propriétés reste grisé s'il n'est pas prévenu qu'elles ont changé.
        Assert.True(vm.AjoutNiveauActif);
        Assert.Contains(nameof(vm.AjoutNiveauActif), avis);
        Assert.Contains(nameof(vm.AjoutFiliereActif), avis);
        Assert.Contains(nameof(vm.AjoutTypeFiliereActif), avis);
    }

    [Fact]
    public async Task Seuls_les_cycles_actives_sont_proposes_pour_un_nouveau_niveau()
    {
        var c = await CreerAsync((_, cy, _, _, _) => { cy.Preactiver(CycleApi.Primaire); cy.Preactiver(CycleApi.Lycee); });

        Assert.Equal(["Primaire", "Lycée"], c.Vm.CyclesDisponibles.Select(o => o.Libelle));
        Assert.False(c.Vm.AucunCycleActif);
        Assert.True(c.Vm.Cycles[1].EstActif);
        Assert.False(c.Vm.Cycles[2].EstActif);
    }

    [Fact]
    public async Task Sans_cycle_active_aucune_creation_n_est_possible_et_la_section_explique_quoi_faire()
    {
        var c = await CreerAsync();

        Assert.True(c.Vm.AucunCycleActif);
        Assert.False(c.Vm.PeutAjouterNiveau);

        c.Vm.NouveauNiveauNom = "6ème";
        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        Assert.Empty(c.Niveaux.Niveaux);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_la_section_sans_afficher_le_texte_technique()
    {
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.College); n.EchecLecture = new InvalidOperationException("SqliteException 14"); });

        Assert.True(c.Vm.ChargementEchoue);
        Assert.Equal("Les niveaux scolaires n'ont pas pu être chargés sur ce poste.", c.Vm.ErreurChargement);
        Assert.False(c.Vm.PeutAjouterNiveau);
    }

    // ---------- Création d'un niveau ----------

    [Fact]
    public async Task Un_niveau_est_cree_dans_le_cycle_choisi_avec_son_examen_et_un_message_qui_le_nomme()
    {
        var c = await CreerAsync((_, cy, _, _, _) => cy.Preactiver(CycleApi.College));

        c.Vm.NouveauNiveauNom = "  3ème  ";
        c.Vm.NouveauNiveauExamen = OptionsTypeExamen.Toutes.First(o => o.Valeur == TypeExamenApi.Bepc);
        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        var cree = Assert.Single(c.Niveaux.Niveaux);
        Assert.Equal("3ème", cree.Nom);
        Assert.Equal(CycleApi.College, cree.Cycle);
        Assert.Equal(TypeExamenApi.Bepc, cree.TypeExamenAssocie);
        Assert.Equal("Le niveau 3ème (Collège) est créé.", c.Vm.MessageSucces);
        Assert.Single(c.Vm.Cycles[2].Niveaux);
        Assert.Equal(string.Empty, c.Vm.NouveauNiveauNom);
        Assert.Null(c.Vm.NouveauNiveauExamen.Valeur);
    }

    [Fact]
    public async Task Un_nom_deja_pris_dans_le_cycle_est_refuse_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.College); n.Niveaux.Add(Niveau("6ème", CycleApi.College)); });

        c.Vm.NouveauNiveauNom = "6EME";
        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        Assert.Equal("Un niveau nommé 6EME existe déjà dans le cycle Collège.", c.Vm.NouveauNiveauNomErreur);
        Assert.Single(c.Niveaux.Niveaux);
    }

    [Fact]
    public async Task Le_meme_nom_reste_possible_dans_un_autre_cycle()
    {
        var c = await CreerAsync((n, cy, _, _, _) =>
        {
            cy.Preactiver(CycleApi.College);
            cy.Preactiver(CycleApi.Lycee);
            n.Niveaux.Add(Niveau("Initiation", CycleApi.College));
        });
        c.Vm.NouveauNiveauCycle = c.Vm.CyclesDisponibles.First(o => o.Cycle == CycleApi.Lycee);

        c.Vm.NouveauNiveauNom = "Initiation";
        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        Assert.Equal(2, c.Niveaux.Niveaux.Count);
    }

    [Fact]
    public async Task Un_nom_vide_donne_un_message_sous_le_champ()
    {
        var c = await CreerAsync((_, cy, _, _, _) => cy.Preactiver(CycleApi.Primaire));

        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        Assert.Equal("Le nom est obligatoire (ex. « 6ème »).", c.Vm.NouveauNiveauNomErreur);
        Assert.Equal("Corrigez les champs signalés en rouge avant d'ajouter le niveau.", c.Vm.MessageErreur);
        Assert.Empty(c.Niveaux.Niveaux);
    }

    [Fact]
    public async Task Un_cycle_ne_depasse_pas_vingt_niveaux()
    {
        var c = await CreerAsync((n, cy, _, _, _) =>
        {
            cy.Preactiver(CycleApi.Primaire);
            for (var i = 1; i <= 20; i++) n.Niveaux.Add(Niveau($"Niveau {i}", CycleApi.Primaire));
        });

        c.Vm.NouveauNiveauNom = "Niveau 21";
        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        Assert.Equal("Le cycle Primaire compte déjà 20 niveaux : c'est le maximum.", c.Vm.NouveauNiveauNomErreur);
        Assert.Equal(20, c.Niveaux.Niveaux.Count);
    }

    [Fact]
    public async Task Un_echec_technique_donne_le_message_de_l_option_et_garde_la_saisie()
    {
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.College); n.EchecEcriture = new InvalidOperationException("constraint failed"); });

        c.Vm.NouveauNiveauNom = "5ème";
        await c.Vm.AjouterNiveauCommand.ExecuteAsync(null);

        Assert.Equal("Le niveau n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", c.Vm.MessageErreur);
        Assert.Equal("5ème", c.Vm.NouveauNiveauNom);
    }

    // ---------- Modification et archivage ----------

    [Fact]
    public async Task Modifier_un_niveau_ouvre_la_modale_et_annonce_la_modification()
    {
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.College); n.Niveaux.Add(Niveau("6ème", CycleApi.College)); });
        c.Modal.Resultat = true;

        await c.Vm.ModifierNiveauCommand.ExecuteAsync(c.Vm.Cycles[2].Niveaux[0]);

        Assert.IsType<ModifierNiveauClasseViewModel>(c.Modal.DerniereModale);
        Assert.Equal("Le niveau 6ème est modifié.", c.Vm.MessageSucces);
    }

    [Fact]
    public async Task Archiver_un_niveau_utilise_est_refuse_avec_le_detail_et_sans_confirmation()
    {
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.Primaire); n.Niveaux.Add(Niveau("CE1", CycleApi.Primaire)); });
        c.Dependants.Niveau = new DependantsArchivage([new ElementDependant("classe", "classes", 3), new ElementDependant("grille tarifaire", "grilles tarifaires", 1)]);

        await c.Vm.ArchiverNiveauCommand.ExecuteAsync(c.Vm.Cycles[1].Niveaux[0]);

        Assert.Equal("Le niveau CE1 est utilisé par 3 classes et 1 grille tarifaire : il ne peut pas être archivé.", c.Vm.MessageErreur);
        Assert.Empty(c.Modal.Confirmations);
        Assert.Empty(c.Niveaux.Archives);
    }

    [Fact]
    public async Task Archiver_un_niveau_libre_apres_confirmation_le_retire_de_la_liste()
    {
        var niveau = Niveau("CE1", CycleApi.Primaire);
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.Primaire); n.Niveaux.Add(niveau); });
        c.Modal.ReponseConfirmation = true;

        await c.Vm.ArchiverNiveauCommand.ExecuteAsync(c.Vm.Cycles[1].Niveaux[0]);

        Assert.Equal([niveau.Id], c.Niveaux.Archives);
        Assert.Equal("Le niveau CE1 est archivé.", c.Vm.MessageSucces);
        Assert.Empty(c.Vm.Cycles[1].Niveaux);
    }

    // ---------- Filières ----------

    [Fact]
    public async Task Les_filieres_ne_sont_visibles_qu_avec_l_enseignement_professionnel()
    {
        var sans = await CreerAsync();
        var avec = await CreerAsync((_, _, _, _, te) => te.Preactiver(TypeEnseignementApi.Professionnel));

        Assert.False(sans.Vm.FilieresVisibles);
        Assert.True(avec.Vm.FilieresVisibles);
    }

    [Fact]
    public async Task Un_type_puis_une_filiere_se_creent_avec_leurs_messages()
    {
        var c = await CreerAsync((_, _, _, _, te) => te.Preactiver(TypeEnseignementApi.Professionnel));
        c.Vm.BasculerFormulaireTypeFiliereCommand.Execute(null);
        Assert.True(c.Vm.AfficherFormulaireTypeFiliere);

        c.Vm.NouveauTypeFiliereCode = "cfpt";
        c.Vm.NouveauTypeFiliereNom = "Formation professionnelle courte";
        await c.Vm.AjouterTypeFiliereCommand.ExecuteAsync(null);

        var type = Assert.Single(c.Types.Types);
        Assert.Equal("CFPT", type.Code);
        Assert.Equal("Le type de filière Formation professionnelle courte est créé. Vous pouvez maintenant y ajouter des filières.", c.Vm.MessageSucces);
        Assert.False(c.Vm.AfficherFormulaireTypeFiliere);
        Assert.Equal(type.Id, c.Vm.TypeFiliereSelectionne?.Id);

        c.Vm.NouvelleFiliereNom = "Électricité";
        await c.Vm.AjouterFiliereCommand.ExecuteAsync(null);

        var filiere = Assert.Single(c.Filieres.Filieres);
        Assert.Equal(type.Id, filiere.TypeFiliereId);
        Assert.Equal("La filière Électricité est créée.", c.Vm.MessageSucces);
        Assert.Equal("Formation professionnelle courte", c.Vm.Filieres[0].TypeNom);
    }

    [Fact]
    public async Task Une_filiere_sans_type_est_refusee_avec_un_message_qui_dit_quoi_faire()
    {
        var c = await CreerAsync((_, _, _, _, te) => te.Preactiver(TypeEnseignementApi.Professionnel));

        c.Vm.NouvelleFiliereNom = "Électricité";
        await c.Vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Equal("Choisissez d'abord un type de filière (ou créez-en un).", c.Vm.NouvelleFiliereTypeErreur);
        Assert.Empty(c.Filieres.Filieres);
    }

    [Fact]
    public async Task Une_filiere_en_double_dans_le_meme_type_est_refusee()
    {
        var type = new TypeFiliereApiDto(Guid.NewGuid(), "BTS", "Brevet de technicien supérieur", false);
        var c = await CreerAsync((_, _, t, f, te) =>
        {
            te.Preactiver(TypeEnseignementApi.Professionnel);
            t.Types.Add(type);
            f.Filieres.Add(new FiliereApiDto(Guid.NewGuid(), "Électricité", type.Id));
        });

        c.Vm.NouvelleFiliereNom = "electricite";
        await c.Vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Equal("Une filière nommée electricite existe déjà dans ce type.", c.Vm.NouvelleFiliereNomErreur);
        Assert.Single(c.Filieres.Filieres);
    }

    [Fact]
    public async Task Un_code_de_type_deja_pris_par_un_type_systeme_est_signale_comme_reserve()
    {
        var c = await CreerAsync((_, _, t, _, te) =>
        {
            te.Preactiver(TypeEnseignementApi.Professionnel);
            t.Types.Add(new TypeFiliereApiDto(Guid.NewGuid(), "CAP", "CAP", Systeme: true));
        });

        c.Vm.NouveauTypeFiliereCode = "cap";
        c.Vm.NouveauTypeFiliereNom = "Autre";

        Assert.Equal("Ce code est réservé à un type fourni par GénieSchool. Choisissez-en un autre.", c.Vm.NouveauTypeFiliereCodeErreur);
    }

    [Fact]
    public async Task Archiver_une_filiere_utilisee_est_refuse_avec_le_nombre_de_classes()
    {
        var type = new TypeFiliereApiDto(Guid.NewGuid(), "BTS", "BTS", false);
        var c = await CreerAsync((_, _, t, f, te) =>
        {
            te.Preactiver(TypeEnseignementApi.Professionnel);
            t.Types.Add(type);
            f.Filieres.Add(new FiliereApiDto(Guid.NewGuid(), "Électricité", type.Id));
        });
        c.Dependants.Filiere = new DependantsArchivage([new ElementDependant("classe", "classes", 2)]);

        await c.Vm.ArchiverFiliereCommand.ExecuteAsync(c.Vm.Filieres[0]);

        Assert.Equal("La filière Électricité est utilisée par 2 classes : elle ne peut pas être archivée.", c.Vm.MessageErreur);
        Assert.Empty(c.Filieres.Archivees);
    }

    // ---------- Droits ----------

    [Fact]
    public async Task Sans_permission_la_section_est_en_lecture_seule_et_refuse_l_archivage()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var c = await CreerAsync((n, cy, _, _, _) => { cy.Preactiver(CycleApi.Primaire); n.Niveaux.Add(Niveau("CE1", CycleApi.Primaire)); });

        Assert.True(c.Vm.EstEnLectureSeule);
        Assert.False(c.Vm.PeutAjouterNiveau);

        await c.Vm.ArchiverNiveauCommand.ExecuteAsync(c.Vm.Cycles[1].Niveaux[0]);

        Assert.Equal("Vous n'avez pas le droit d'archiver un niveau scolaire. Demandez à un administrateur de le faire.", c.Vm.MessageErreur);
        Assert.Empty(c.Niveaux.Archives);
    }
}
