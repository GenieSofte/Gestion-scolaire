using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Parametres;
using GenieSoft.Domain.Bulletins;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Réalise RÉELLEMENT les vues de l'onglet Académique (RAPPORT.md §96, Phase 1) dans une fenêtre sans affichage : le build ne
/// garantit ni que les ressources et gabarits se résolvent à l'exécution, ni que les boutons sont reliés aux bonnes commandes, ni que la
/// mise en page tient sur un écran étroit. Les ViewModels sont testés par ailleurs ; ici on vérifie ce que la vue en fait.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresAcademiqueVuesTests : IDisposable
{
    public ParametresAcademiqueVuesTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly DateTime Debut = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    private static Window Realiser(Control vue, double largeur = 1100, double hauteur = 1400)
    {
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = vue };
        fenetre.Show();
        Remesurer(fenetre);
        return fenetre;
    }

    private static void Remesurer(Window fenetre)
    {
        // UpdateLayout() exécute les invalidations en attente ; deux passes pour que les ItemsControl réalisent puis mesurent leurs conteneurs.
        for (var i = 0; i < 2; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    /// <summary>Texte d'un TextBlock, y compris lorsqu'il est composé de plusieurs Run (alors <c>Text</c> reste vide).</summary>
    private static string Contenu(TextBlock t) =>
        !string.IsNullOrEmpty(t.Text) ? t.Text : string.Concat(t.Inlines?.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text) ?? []);

    private static string[] Textes(Visual vue) =>
        vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(Contenu).ToArray();

    private static Button BoutonParCommande(Visual vue, object commande) =>
        vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, commande));

    private static async Task<(ParametresAcademiqueViewModel Vm, FauxAnnees Annees, FauxPeriodes Periodes, FauxNiveaux Niveaux, FauxCycles Cycles,
        FauxTypesEvaluation Types, FauxStatutsEleves StatutsEleves, FauxStatutsEnseignants StatutsEnseignants, FauxEtablissement Etab)> CreerAsync(
        bool professionnel = false, Action<FauxAnnees, FauxPeriodes>? preparer = null, bool avecBulletins = false)
    {
        var annees = new FauxAnnees();
        var periodes = new FauxPeriodes();
        var niveaux = new FauxNiveaux();
        var cycles = new FauxCycles();
        var types = new FauxTypesEvaluation();
        var statutsEleves = new FauxStatutsEleves();
        var statutsEnseignants = new FauxStatutsEnseignants();
        var etab = new FauxEtablissement();
        var typesEnseignement = new FauxTypesEnseignement();
        if (professionnel) typesEnseignement.Preactiver(TypeEnseignementApi.Professionnel);
        preparer?.Invoke(annees, periodes);

        var structure = new ParametresStructureViewModel(etab, typesEnseignement, cycles, new FauxReverification(), new FauxServiceModal());
        await structure.ChargerAsync();
        var modal = new FauxServiceModal();
        var dependants = new FauxDependants();
        ModelesBulletinViewModel? modeles = null;
        if (avecBulletins)
        {
            var gabarits = new FauxGabarits();
            gabarits.Gabarits.Add(FauxGabarits.Fourni(ModelesBulletinPrets.NomCollegeLycee, ModelesBulletinPrets.CollegeLycee));
            gabarits.Gabarits.Add(FauxGabarits.Fourni(ModelesBulletinPrets.NomFormationProfessionnelle, ModelesBulletinPrets.FormationProfessionnelle));
            gabarits.Gabarits.Add(FauxGabarits.Propre("Collège Saint-Jean", ModelesBulletinPrets.CollegeLycee, parDefaut: true));
            niveaux.Niveaux.Add(new NiveauClasseApiDto(Guid.NewGuid(), "6e", CycleApi.College));
            modeles = new ModelesBulletinViewModel(gabarits, niveaux, new FauxModelesBulletin(), modal);
        }

        var vm = new ParametresAcademiqueViewModel(
            new AnneesScolairesViewModel(annees, periodes, dependants, modal),
            new ReglesAcademiquesViewModel(etab),
            new NiveauxFilieresViewModel(niveaux, cycles, new FauxTypesFilieres(), new FauxFilieres(), structure, dependants, modal),
            new TypesEvaluationViewModel(types, dependants, modal),
            new StatutsElevesViewModel(statutsEleves),
            new StatutsEnseignantsViewModel(statutsEnseignants),
            modeles);
        await Task.WhenAll(vm.Annees.ChargerAsync(), vm.Regles.ChargerAsync(), vm.Niveaux.ChargerAsync(), vm.TypesEvaluation.ChargerAsync(),
            vm.StatutsEleves.ChargerAsync(), vm.StatutsEnseignants.ChargerAsync());
        if (modeles is not null)
        {
            await modeles.ChargerAsync();
        }
        return (vm, annees, periodes, niveaux, cycles, types, statutsEleves, statutsEnseignants, etab);
    }

    // ---------- Navigation ----------

    [AvaloniaFact]
    public async Task La_barre_de_sous_onglets_affiche_les_six_sections_et_une_seule_est_visible_a_la_fois()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        var vue = new ParametresAcademiqueView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var onglets = vue.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("sous-onglet") && b.IsEffectivelyVisible).ToList();
            Assert.Equal(
                ["Années scolaires", "Règles", "Niveaux et filières", "Types d'évaluation", "Pièces du dossier", "Statuts des élèves", "Statuts des enseignants"],
                onglets.Select(b => (string)((TextBlock)b.Content!).Text!).ToArray());
            Assert.True(onglets[0].Classes.Contains("selected"));
            Assert.True(vue.GetVisualDescendants().OfType<AnneesScolairesView>().Single().IsEffectivelyVisible);
            Assert.False(vue.GetVisualDescendants().OfType<ReglesAcademiquesView>().Single().IsEffectivelyVisible);

            // Un clic sur « Règles » (commande réelle du bouton) change de section.
            onglets[1].Command!.Execute(onglets[1].CommandParameter);
            Remesurer(fenetre);

            Assert.Equal("regles", vm.SectionCle);
            Assert.True(vue.GetVisualDescendants().OfType<ReglesAcademiquesView>().Single().IsEffectivelyVisible);
            Assert.False(vue.GetVisualDescendants().OfType<AnneesScolairesView>().Single().IsEffectivelyVisible);
            Assert.True(onglets[1].Classes.Contains("selected"));
            Assert.False(onglets[0].Classes.Contains("selected"));
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Chaque_sous_onglet_a_un_nom_accessible()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        var vue = new ParametresAcademiqueView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var noms = vue.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("sous-onglet") && b.IsEffectivelyVisible).Select(AutomationProperties.GetName).ToList();

            Assert.All(noms, n => Assert.StartsWith("Section ", n));
            Assert.Equal(7, noms.Count);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task La_section_Bulletins_apparait_apres_les_types_d_evaluation_quand_ses_services_sont_fournis()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(avecBulletins: true);
        var vue = new ParametresAcademiqueView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var onglets = vue.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("sous-onglet") && b.IsEffectivelyVisible).ToList();
            Assert.Equal(
                ["Années scolaires", "Règles", "Niveaux et filières", "Types d'évaluation", "Bulletins", "Pièces du dossier", "Statuts des élèves", "Statuts des enseignants"],
                onglets.Select(b => (string)((TextBlock)b.Content!).Text!).ToArray());
            Assert.False(vue.GetVisualDescendants().OfType<ModelesBulletinView>().Single().IsEffectivelyVisible);

            onglets[4].Command!.Execute(onglets[4].CommandParameter);
            Remesurer(fenetre);

            Assert.Equal("bulletins", vm.SectionCle);
            var section = vue.GetVisualDescendants().OfType<ModelesBulletinView>().Single();
            Assert.True(section.IsEffectivelyVisible);
            var textes = Textes(section);
            Assert.Contains(ModelesBulletinPrets.NomCollegeLycee, textes);
            Assert.Contains(ModelesBulletinPrets.NomFormationProfessionnelle, textes);
            Assert.Contains("Collège Saint-Jean", textes);
            Assert.Contains("· modèle par défaut", textes);
            Assert.Contains("6e", textes);
            Assert.Single(section.GetVisualDescendants().OfType<ComboBox>());
        }
        finally { fenetre.Close(); }
    }

    // ---------- Années scolaires ----------

    [AvaloniaFact]
    public async Task La_section_Annees_liste_les_annees_avec_leurs_dates_et_le_repere_En_cours_et_ses_boutons_sont_relies()
    {
        var aujourdhui = DateTime.Today;
        var courante = new AnneeScolaireApiDto(Guid.NewGuid(), "Année courante", aujourdhui.AddMonths(-3), aujourdhui.AddMonths(6));
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, p) =>
        {
            a.Annees.Add(courante);
            a.Annees.Add(new AnneeScolaireApiDto(Guid.NewGuid(), "2024-2025", new DateTime(2024, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
        });
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue);
        try
        {
            var textes = Textes(vue);
            Assert.Contains("Année courante", textes);
            Assert.Contains("2024-2025", textes);
            Assert.Contains("01/09/2024 – 30/06/2025", textes);
            Assert.Contains("En cours", textes);
            Assert.Contains("Périodes pédagogiques de Année courante", textes);
            Assert.Contains("Cette année n'a pas encore de période de notation.", textes);

            Assert.True(BoutonParCommande(vue, vm.Annees.AjouterAnneeScolaireCommand).IsVisible);
            Assert.Equal("Créer l'année scolaire", Textes(BoutonParCommande(vue, vm.Annees.AjouterAnneeScolaireCommand)).Single());
            var generer = vue.GetVisualDescendants().OfType<Button>().Where(b => ReferenceEquals(b.Command, vm.Annees.GenererPeriodesCommand)).ToList();
            Assert.Equal(["trimestres", "semestres"], generer.Select(b => (string)b.CommandParameter!));
            Assert.All(generer, b => Assert.True(b.IsEffectivelyVisible));
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Le_menu_d_une_annee_resout_ses_commandes_via_ElementName_depuis_le_popup()
    {
        var annee = new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", Debut, Fin);
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, _) => a.Annees.Add(annee));
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue);
        try
        {
            var menu = vue.GetVisualDescendants().OfType<Button>()
                .Single(b => b.Flyout is Flyout && AutomationProperties.GetName(b) == "Actions sur 2026-2027");
            var flyout = (Flyout)menu.Flyout!;
            flyout.ShowAt(menu);

            var contenu = (Control)flyout.Content!;
            var archiver = contenu.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Archiver").GetVisualAncestors().OfType<Button>().First();
            var modifier = contenu.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Modifier").GetVisualAncestors().OfType<Button>().First();

            Assert.Same(vm.Annees.ArchiverAnneeCommand, archiver.Command);
            Assert.Same(vm.Annees.ModifierAnneeCommand, modifier.Command);
            Assert.NotNull(archiver.CommandParameter);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Sans_permission_la_section_Annees_affiche_la_lecture_seule_et_masque_les_formulaires_et_les_menus()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, _) => a.Annees.Add(new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", Debut, Fin)));
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue);
        try
        {
            Assert.Contains("Lecture seule", Textes(vue));
            Assert.False(vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.Annees.AjouterAnneeScolaireCommand)).IsEffectivelyVisible);
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<Button>(), b => b.Flyout is Flyout && b.IsEffectivelyVisible);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Un_echec_de_chargement_affiche_le_message_et_le_bouton_Reessayer_relie_a_la_commande()
    {
        var (vm, annees, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, _) => a.EchecLecture = new InvalidOperationException("boom"));
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue);
        try
        {
            Assert.Contains("Les années scolaires n'ont pas pu être chargées sur ce poste.", Textes(vue));
            var reessayer = BoutonParCommande(vue, vm.Annees.ReessayerChargementCommand);
            Assert.True(reessayer.IsEffectivelyVisible);
            Assert.Equal("Réessayer", reessayer.Content);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Le_resultat_d_une_action_s_affiche_dans_la_banniere_en_haut_de_la_section()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        vm.Annees.NouvelleAnneeDebut = new DateTimeOffset(2027, 9, 1, 0, 0, 0, TimeSpan.Zero);
        vm.Annees.NouvelleAnneeFin = new DateTimeOffset(2028, 6, 30, 0, 0, 0, TimeSpan.Zero);
        await vm.Annees.AjouterAnneeScolaireCommand.ExecuteAsync(null);
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue);
        try
        {
            var bannieres = vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>().Where(b => b.IsEffectivelyVisible).ToList();
            var succes = Assert.Single(bannieres, b => b.Classes.Contains("success"));
            Assert.Equal("L'année scolaire 2027-2028 est créée. Ajoutez maintenant ses périodes de notation.", succes.Text);
        }
        finally { fenetre.Close(); }
    }

    // ---------- Règles ----------

    [AvaloniaFact]
    public async Task La_section_Regles_affiche_les_valeurs_enregistrees_et_dit_honnetement_ce_qui_est_applique()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        var vue = new ReglesAcademiquesView { DataContext = vm.Regles };
        var fenetre = Realiser(vue);
        try
        {
            var champs = vue.GetVisualDescendants().OfType<NumericUpDown>().ToList();
            // Seuil de passage, note de conduite par défaut (vide : la conduite se note par des évaluations), coefficient de la conduite
            // (1 tant que l'école n'en a pas choisi), délai de justification.
            Assert.Equal([10m, null, 1m, 5m], champs.Select(c => c.Value).ToArray());
            Assert.All(champs, c => Assert.True(c.IsEnabled));

            var textes = Textes(vue);
            Assert.DoesNotContain("Pas encore appliqué", textes);
            Assert.Equal(4, textes.Count(t => t == "Appliqué")); // seuil de passage, conduite, délai de justification, blocage du bulletin
            Assert.DoesNotContain(textes, t => t.StartsWith("Capacité maximale", StringComparison.Ordinal));
            Assert.Contains("Saisie manuelle", vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>().Select(b => b.Title).ToArray());
            // Sans service de numérotation, le choix Manuel / Automatique (RAPPORT.md §139) n'est pas proposé.
            Assert.All(vue.GetVisualDescendants().OfType<RadioButton>(), r => Assert.False(r.IsEffectivelyVisible));
            Assert.Single(vue.GetVisualDescendants().OfType<ToggleSwitch>(),
                t => Avalonia.Automation.AutomationProperties.GetName(t) == "Blocage du bulletin en cas d'impayé");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Un_echec_de_chargement_verrouille_les_champs_des_regles_et_affiche_Reessayer()
    {
        var (vm, _, _, _, _, _, _, _, etab) = await CreerAsync();
        etab.EchecLecture = new InvalidOperationException("boom");
        await vm.Regles.ChargerAsync();
        var vue = new ReglesAcademiquesView { DataContext = vm.Regles };
        var fenetre = Realiser(vue);
        try
        {
            Assert.Contains("Règles indisponibles", vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>().Select(b => b.Title).ToArray());
            Assert.All(vue.GetVisualDescendants().OfType<NumericUpDown>(), c => Assert.False(c.IsEnabled));
            Assert.True(BoutonParCommande(vue, vm.Regles.ReessayerChargementCommand).IsEffectivelyVisible);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Une_erreur_de_saisie_s_affiche_sous_le_champ_concerne()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        vm.Regles.SeuilMoyennePassage = 25m;
        var vue = new ReglesAcademiquesView { DataContext = vm.Regles };
        var fenetre = Realiser(vue);
        try
        {
            var champ = vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Field>().Single(f => f.Label == "Seuil de moyenne pour le passage");
            Assert.Equal("Le seuil doit être compris entre 0 et 20.", champ.Error);
        }
        finally { fenetre.Close(); }
    }

    // ---------- Niveaux et filières ----------

    [AvaloniaFact]
    public async Task La_section_Niveaux_groupe_par_cycle_et_son_formulaire_n_offre_que_les_cycles_actives()
    {
        var (vm, _, _, niveaux, cycles, _, _, _, _) = await CreerAsync(professionnel: false);
        cycles.Preactiver(CycleApi.College);
        niveaux.Niveaux.Add(new NiveauClasseApiDto(Guid.NewGuid(), "6ème", CycleApi.College, TypeExamenApi.Bepc));
        await vm.Niveaux.ChargerAsync();
        var vue = new NiveauxFilieresView { DataContext = vm.Niveaux };
        var fenetre = Realiser(vue);
        try
        {
            var textes = Textes(vue);
            Assert.Contains("Jardin d'enfants", textes);
            Assert.Contains("Collège", textes);
            Assert.Contains("6ème", textes);
            Assert.Contains("1 niveau", textes);
            Assert.Contains("BEPC", vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Badge>().Where(b => b.IsEffectivelyVisible).Select(b => b.Content as string).ToArray());
            Assert.Equal(3, textes.Count(t => t == "Cycle non activé"));

            var combos = vue.GetVisualDescendants().OfType<ComboBox>().ToList();
            var cycle = combos.First(c => AutomationProperties.GetName(c) == "Cycle du nouveau niveau");
            Assert.Equal(["Collège"], cycle.Items.OfType<OptionCycle>().Select(o => o.Libelle).ToArray());

            // Les filières ne sont pas proposées sans l'enseignement professionnel.
            Assert.DoesNotContain("Filières professionnelles", textes);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Sans_cycle_active_la_section_Niveaux_explique_quoi_faire_et_masque_le_formulaire()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        var vue = new NiveauxFilieresView { DataContext = vm.Niveaux };
        var fenetre = Realiser(vue);
        try
        {
            Assert.Contains("Aucun cycle activé", vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>().Where(b => b.IsEffectivelyVisible).Select(b => b.Title).ToArray());
            Assert.False(BoutonParCommande(vue, vm.Niveaux.AjouterNiveauCommand).IsEffectivelyVisible);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Les_filieres_apparaissent_avec_l_enseignement_professionnel()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(professionnel: true);
        var vue = new NiveauxFilieresView { DataContext = vm.Niveaux };
        var fenetre = Realiser(vue);
        try
        {
            Assert.Contains("Filières professionnelles", Textes(vue));
            Assert.True(BoutonParCommande(vue, vm.Niveaux.AjouterFiliereCommand).IsEffectivelyVisible);
        }
        finally { fenetre.Close(); }
    }

    // ---------- Types d'évaluation ----------

    [AvaloniaFact]
    public async Task La_section_Types_affiche_les_types_systeme_verrouilles_et_le_code_propose()
    {
        var (vm, _, _, _, _, types, _, _, _) = await CreerAsync();
        types.Types.Add(new TypeEvaluationApiDto(Guid.NewGuid(), "EXAMEN", "Examen", Systeme: true));
        types.Types.Add(new TypeEvaluationApiDto(Guid.NewGuid(), "TP", "Travaux pratiques", Systeme: false));
        await vm.TypesEvaluation.ChargerAsync();
        vm.TypesEvaluation.NouveauLibelle = "Oral";
        var vue = new TypesEvaluationView { DataContext = vm.TypesEvaluation };
        var fenetre = Realiser(vue);
        try
        {
            var textes = Textes(vue);
            Assert.Contains("Examen", textes);
            Assert.Contains("Travaux pratiques", textes);
            Assert.Contains(textes, t => t.Contains("Code : EXAMEN") && t.Contains("Fourni par GénieSchool"));
            Assert.Contains(textes, t => t.Contains("Code : TP") && t.Contains("Propre à votre établissement"));
            Assert.Equal("ORAL", vue.GetVisualDescendants().OfType<TextBox>().Single(t => AutomationProperties.GetName(t).StartsWith("Code du nouveau")).Text);
            // Un seul menu « … » : celui du type personnalisé (le type système n'a rien à modifier).
            Assert.Single(vue.GetVisualDescendants().OfType<Button>(), b => b.Flyout is Flyout && b.IsEffectivelyVisible);
        }
        finally { fenetre.Close(); }
    }

    // ---------- Statuts ----------

    [AvaloniaFact]
    public async Task Les_statuts_d_eleves_offrent_le_choix_des_effectifs_et_les_statuts_d_enseignants_non()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync();
        var vueEleves = new ReferentielStatutsView { DataContext = vm.StatutsEleves };
        var vueEnseignants = new ReferentielStatutsView { DataContext = vm.StatutsEnseignants };
        var fenetreEleves = Realiser(vueEleves);
        var fenetreEnseignants = Realiser(vueEnseignants);
        try
        {
            Assert.Contains("Statuts des élèves", Textes(vueEleves));
            Assert.Contains("Statuts des enseignants", Textes(vueEnseignants));

            var radios = vueEleves.GetVisualDescendants().OfType<RadioButton>().Where(r => r.IsEffectivelyVisible).ToList();
            Assert.Equal(["Hors effectifs", "Dans les effectifs"], radios.Select(r => (string)r.Content!).ToArray());
            Assert.DoesNotContain(vueEnseignants.GetVisualDescendants().OfType<RadioButton>(), r => r.IsEffectivelyVisible);

            // Le bouton « Dans les effectifs » est relié à la bonne commande et met à jour la conséquence écrite.
            radios[1].Command!.Execute(null);
            Remesurer(fenetreEleves);
            Assert.True(vm.StatutsEleves.CompteDansLesEffectifs);
            Assert.Contains("Les élèves de ce statut sont comptés dans les effectifs", string.Join(" ", Textes(vueEleves)));
        }
        finally
        {
            fenetreEleves.Close();
            fenetreEnseignants.Close();
        }
    }

    // ---------- Écran étroit ----------

    [AvaloniaFact]
    public async Task Sur_un_ecran_etroit_les_deux_colonnes_des_annees_s_empilent_et_rien_ne_deborde()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, _) => a.Annees.Add(new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", Debut, Fin)));
        vm.Annees.EstCompact = true;
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue, largeur: 420, hauteur: 2400);
        try
        {
            var cartes = vue.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("card")).ToList();
            Assert.Equal(2, cartes.Count);
            var haut = cartes[0].TranslatePoint(new Point(0, 0), vue)!.Value;
            var bas = cartes[1].TranslatePoint(new Point(0, 0), vue)!.Value;
            Assert.True(bas.Y >= haut.Y + cartes[0].Bounds.Height - 1, "La carte des périodes doit passer SOUS la carte des années.");
            Assert.True(cartes[0].Bounds.Width <= 420 && cartes[1].Bounds.Width <= 420);

            // Aucun contrôle ne dépasse la largeur de la fenêtre.
            var largeurFenetre = fenetre.ClientSize.Width;
            foreach (var controle in vue.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && c.Bounds.Width > 0))
            {
                var droite = controle.TranslatePoint(new Point(controle.Bounds.Width, 0), fenetre)?.X ?? 0;
                Assert.True(droite <= largeurFenetre + 1, $"{controle.GetType().Name} déborde à droite ({droite:0} > {largeurFenetre:0}).");
            }
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Sur_un_ecran_large_les_deux_colonnes_des_annees_sont_cote_a_cote()
    {
        var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, _) => a.Annees.Add(new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", Debut, Fin)));
        var vue = new AnneesScolairesView { DataContext = vm.Annees };
        var fenetre = Realiser(vue, largeur: 1100);
        try
        {
            var cartes = vue.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("card")).ToList();
            var gauche = cartes[0].TranslatePoint(new Point(0, 0), vue)!.Value;
            var droite = cartes[1].TranslatePoint(new Point(0, 0), vue)!.Value;
            Assert.True(droite.X > gauche.X + cartes[0].Bounds.Width - 1, "La carte des périodes doit être à DROITE de la carte des années.");
            Assert.Equal(380, cartes[0].Bounds.Width, 1);
        }
        finally { fenetre.Close(); }
    }

    /// <summary>Formulaire pré-rempli (2027-2028), puis état d'erreur « existe déjà » : rien ne déborde, à 4 largeurs. Captures dans
    /// CAPTURES_ANNEES si la variable est posée.</summary>
    [AvaloniaFact]
    public async Task Le_formulaire_pre_rempli_et_son_erreur_tiennent_a_toutes_les_largeurs()
    {
        var dossier = Environment.GetEnvironmentVariable("CAPTURES_ANNEES");
        foreach (var largeur in new[] { 1500d, 1280d, 1100d, 700d })
        {
            foreach (var erreur in new[] { false, true })
            {
                var (vm, _, _, _, _, _, _, _, _) = await CreerAsync(preparer: (a, _) => a.Annees.Add(new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", Debut, Fin)));
                vm.Annees.EstCompact = largeur < 900;
                Assert.Equal("2027-2028", vm.Annees.NouvelleAnneeLibelle);
                if (erreur) vm.Annees.NouvelleAnneeLibelle = "2026-2027";
                var vue = new AnneesScolairesView { DataContext = vm.Annees };
                var fenetre = Realiser(vue, largeur: largeur, hauteur: 1000);
                try
                {
                    if (erreur) Assert.Contains("Une année nommée 2026-2027 existe déjà.", Textes(vue));
                    foreach (var controle in vue.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && c.Bounds.Width > 0))
                    {
                        var droite = controle.TranslatePoint(new Point(controle.Bounds.Width, 0), fenetre)?.X ?? 0;
                        Assert.True(droite <= fenetre.ClientSize.Width + 1, $"{controle.GetType().Name} déborde à droite à {largeur:0} px.");
                    }
                    if (!string.IsNullOrEmpty(dossier))
                    {
                        System.IO.Directory.CreateDirectory(dossier);
                        Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(fenetre)!.Save(System.IO.Path.Combine(dossier, $"annees-{largeur:0}{(erreur ? "-erreur" : "")}.png"));
                    }
                }
                finally { fenetre.Close(); }
            }
        }
    }

    // ---------- L'écran Paramètres réalisé dans son ensemble ----------

    [AvaloniaFact]
    public async Task L_ecran_Parametres_affiche_l_onglet_Academique_a_sous_onglets_et_la_barre_des_regles()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        var (academique, _, _, _, _, _, _, _, _) = await CreerAsync();
        // Même ViewModel de bout en bout : on pose sa propre instance dans le ViewModel de l'écran via la vue de l'onglet.
        var vue = new ParametresAcademiqueView { DataContext = academique };
        var fenetre = Realiser(vue);
        try
        {
            academique.SelectionnerSectionCommand.Execute("regles");
            Remesurer(fenetre);
            Assert.Contains("Règles académiques", Textes(vue));
            Assert.Contains("Passage en classe supérieure", Textes(vue));
            Assert.Contains("Numérotation des matricules", Textes(vue));
            Assert.Contains("Règles de fonctionnement", Textes(vue));
        }
        finally { fenetre.Close(); }
    }
}
