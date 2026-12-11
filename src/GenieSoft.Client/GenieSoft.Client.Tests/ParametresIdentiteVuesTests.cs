using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Modals;
using GenieSoft.Client.Views.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Réalise RÉELLEMENT les vues de l'onglet Identité (RAPPORT.md §93) dans une fenêtre sans affichage : le build ne
/// garantit ni que les ressources, convertisseurs et gabarits se résolvent à l'exécution, ni que les boutons sont reliés
/// aux bonnes commandes. Les ViewModels sont testés par ailleurs ; ici on vérifie ce que la vue en fait.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresIdentiteVuesTests : IDisposable
{
    public ParametresIdentiteVuesTests()
    {
        SessionUtilisateur.Fermer();
        GenieSoft.Client.Services.ProfilEnseignement.Definir(null); // sinon lecture de la base réelle, jamais terminée ici
    }

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        GenieSoft.Client.Services.ProfilEnseignement.Oublier();
    }

    private static Window Realiser(Control vue, double largeur = 900, double hauteur = 1200)
    {
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = vue };
        fenetre.Show();
        Remesurer(fenetre);
        return fenetre;
    }

    private static void Remesurer(Window fenetre)
    {
        // UpdateLayout() exécute les invalidations en attente : un simple Measure() sur la fenêtre est ignoré tant qu'elle
        // se croit à jour, et les contrôles devenus visibles n'auraient alors jamais leur gabarit appliqué. Deux passes :
        // les ItemsControl réalisent leurs conteneurs à la première, qui sont mesurés à la seconde.
        for (var i = 0; i < 2; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
    }

    // ---------- Vue « Informations générales / Documents officiels » ----------

    [AvaloniaFact]
    public async Task La_vue_Identite_affiche_les_deux_cartes_avec_tous_les_champs_dont_la_region_et_aucune_case_a_cocher()
    {
        var etab = new FauxEtablissement();
        var vm = new ParametresGeneralViewModel(etab);
        await AttendreAsync(() => !vm.EstEnCoursChargementIdentite);
        var vue = new ParametresIdentiteView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var titres = vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains("Informations générales", titres);
            Assert.Contains("Documents officiels", titres);

            var champs = vue.GetVisualDescendants().OfType<TextBox>().Select(t => t.Text).ToList();
            Assert.Contains("Complexe Scolaire Le Sahel", champs);
            Assert.Contains("Niamey", champs);
            Assert.Contains("Amadou Sahel", champs);
            Assert.Contains("Directeur", champs);

            var libelles = vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Field>().Select(f => f.Label).ToList();
            Assert.Contains("Région", libelles);
            Assert.Contains("Nom de l'établissement", libelles);
            Assert.DoesNotContain("Numéro d'agrément", libelles); // il appartient à la carte des décisions définitives

            // Les choix irréversibles ne sont plus des cases à cocher dans cette vue.
            Assert.Empty(vue.GetVisualDescendants().OfType<CheckBox>());
        }
        finally { fenetre.Close(); }
    }

    /// <summary>§208 : couleur libre, aperçu, « Rétablir » et place du logo, aux trois largeurs de référence et sur un écran étroit. Saisir un code
    /// dans le champ change l'aperçu ; rien ne déborde à droite. Captures dans CAPTURES_PARAMETRES si la variable est posée.</summary>
    [AvaloniaTheory]
    [InlineData(1100, 900)]
    [InlineData(1280, 900)]
    [InlineData(1500, 900)]
    [InlineData(700, 1400)]
    public async Task La_couleur_libre_et_la_place_du_logo_s_affichent_et_tiennent_dans_la_largeur(double largeur, double hauteur)
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Admin", [CodesPermission.EtablissementConsulter, CodesPermission.EtablissementModifier]);
        var etab = new FauxEtablissement();
        var vm = new ParametresGeneralViewModel(etab);
        await AttendreAsync(() => !vm.EstEnCoursChargementIdentite);
        var vue = new ParametresIdentiteView { DataContext = vm };
        var fenetre = Realiser(vue, largeur, hauteur);
        try
        {
            vm.LogoUrl = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
            var champ = vue.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "CouleurLibre");
            champ.Text = "#FFF59D";
            Remesurer(fenetre);

            Assert.Equal("#FFF59D", vm.CouleurCarte);
            var apercu = vue.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "ApercuCouleurCarte");
            Assert.True(apercu.IsEffectivelyVisible);
            Assert.Contains(vue.GetVisualDescendants().OfType<Button>(), b => Equals(b.Content, "Rétablir la couleur par défaut") && b.IsEffectivelyVisible);
            Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == vm.MessageAjustementCouleur && t.IsEffectivelyVisible);
            Assert.True(vue.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "PositionLogoCarte").IsEffectivelyVisible);
            foreach (var controle in new Control[] { apercu, champ })
            {
                var droite = controle.TranslatePoint(new Point(controle.Bounds.Width, 0), fenetre)!.Value.X;
                Assert.True(droite <= largeur + 0.5, $"{controle.Name} déborde à droite ({droite:0} px pour {largeur:0}).");
            }

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_PARAMETRES");
            if (!string.IsNullOrEmpty(dossier))
            {
                System.IO.Directory.CreateDirectory(dossier);
                fenetre.CaptureRenderedFrame()!.Save(System.IO.Path.Combine(dossier, $"identite-couleur-{largeur:0}.png"));
            }
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task La_vue_Identite_montre_le_pays_la_liste_des_regions_et_l_apercu_des_mentions_officielles()
    {
        var vm = new ParametresGeneralViewModel(new FauxEtablissement());
        await AttendreAsync(() => !vm.EstEnCoursChargementIdentite);
        var vue = new ParametresIdentiteView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var textes = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Contains("Mentions officielles", textes);
            Assert.Contains("RÉPUBLIQUE DU NIGER", textes);
            Assert.Contains("D.R.E.S / Niamey", textes);

            var region = Assert.Single(vue.GetVisualDescendants().OfType<AutoCompleteBox>());
            Assert.Equal("Niamey", region.Text);
            Assert.Equal(FauxEtablissement.RegionsNiger, region.ItemsSource!.Cast<string>());

            var libelles = vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Field>().Select(f => f.Label).ToList();
            Assert.Contains("Pays", libelles);
            Assert.Contains("Intitulé de l'État", libelles);
            Assert.Contains("Direction régionale", libelles);

            // L'aperçu suit la saisie avant l'enregistrement.
            vm.IntituleEtat = "République du Mali";
            Remesurer(fenetre);
            textes = vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains("RÉPUBLIQUE DU MALI", textes);

            // Écran étroit : la vue se replie sans erreur et garde la carte des mentions.
            fenetre.Width = 420;
            Remesurer(fenetre);
            Assert.Contains("Mentions officielles", vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Les_champs_passent_en_lecture_seule_quand_le_chargement_a_echoue_et_le_bouton_Reessayer_est_relie()
    {
        var etab = new FauxEtablissement { EchecLecture = new GenieSoft.Domain.Exceptions.DomainException("Établissement introuvable en local — synchronisez d'abord.") };
        var vm = new ParametresGeneralViewModel(etab);
        await AttendreAsync(() => !vm.EstEnCoursChargementIdentite);
        var vue = new ParametresIdentiteView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            Assert.All(vue.GetVisualDescendants().OfType<TextBox>(), t => Assert.True(t.IsReadOnly || !t.IsEffectivelyEnabled)); // région : AutoCompleteBox désactivée

            var reessayer = vue.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Réessayer");
            Assert.True(reessayer.IsEffectivelyVisible);
            Assert.Same(vm.ReessayerChargementCommand, reessayer.Command);

            var textes = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Contains(textes, t => t != null && t.Contains("Le formulaire est verrouillé"));
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Le_bandeau_lecture_seule_n_apparait_que_sans_la_permission_de_modification()
    {
        var vm = new ParametresGeneralViewModel(new FauxEtablissement());
        await AttendreAsync(() => !vm.EstEnCoursChargementIdentite);
        var vue = new ParametresIdentiteView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>(), b => b.IsEffectivelyVisible && b.Title == "Lecture seule");
        }
        finally { fenetre.Close(); }

        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var vm2 = new ParametresGeneralViewModel(new FauxEtablissement());
        await AttendreAsync(() => !vm2.EstEnCoursChargementIdentite);
        var vue2 = new ParametresIdentiteView { DataContext = vm2 };
        var fenetre2 = Realiser(vue2);
        try
        {
            Assert.Contains(vue2.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>(), b => b.IsEffectivelyVisible && b.Title == "Lecture seule");
            Assert.All(vue2.GetVisualDescendants().OfType<TextBox>(), t => Assert.True(t.IsReadOnly || !t.IsEffectivelyEnabled)); // région : AutoCompleteBox désactivée
        }
        finally { fenetre2.Close(); }
    }

    // ---------- Carte « Décisions définitives » ----------

    [AvaloniaFact]
    public async Task La_carte_des_decisions_liste_chaque_decision_avec_son_etat_et_des_boutons_qui_ouvrent_l_assistant()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Admin",
            [CodesPermission.EtablissementModifier, CodesPermission.EtablissementCycleCreer, CodesPermission.EtablissementTypeEnseignementCreer]);
        var cycles = new FauxCycles();
        cycles.Preactiver(CycleApi.Primaire);
        var vm = new ParametresStructureViewModel(new FauxEtablissement(), new FauxTypesEnseignement(), cycles, new FauxReverification(), new FauxServiceModal());
        await AttendreAsync(() => !vm.EstEnChargement);
        var vue = new ParametresDecisionsView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var textes = vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains("Décisions définitives", textes);
            Assert.Contains("Jardin d'enfants", textes);
            Assert.Contains("Collège", textes);
            Assert.Contains("Professionnel", textes);
            Assert.Contains(textes, t => t != null && t.StartsWith("Activé le "));       // Primaire, déjà décidé
            Assert.Contains("Non défini", textes);                                         // agrément

            // 3 cycles + 2 types à activer, + l'agrément à définir ; le cycle Primaire déjà actif n'a plus de bouton.
            var actions = vue.GetVisualDescendants().OfType<Button>()
                .Where(b => b.IsEffectivelyVisible && (b.Content as string) is "Activer…" or "Définir…").ToList();
            Assert.Equal(6, actions.Count);
            Assert.All(actions, b =>
            {
                Assert.Same(vm.OuvrirAssistantCommand, b.Command);
                Assert.IsType<DecisionDefinitive>(b.CommandParameter);
                Assert.True(b.IsEffectivelyEnabled);
            });

            Assert.Empty(vue.GetVisualDescendants().OfType<CheckBox>());
            var principal = vue.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Définir les décisions…");
            Assert.True(principal.IsEffectivelyVisible);
            Assert.Same(vm.OuvrirAssistantCommand, principal.Command);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Sans_les_droits_les_boutons_d_action_sont_inactifs_et_le_bandeau_explique_pourquoi()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var vm = new ParametresStructureViewModel(new FauxEtablissement(), new FauxTypesEnseignement(), new FauxCycles(), new FauxReverification(), new FauxServiceModal());
        await AttendreAsync(() => !vm.EstEnChargement);
        var vue = new ParametresDecisionsView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            Assert.Contains(vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>(), b => b.IsEffectivelyVisible && b.Title == "Lecture seule");
            var actions = vue.GetVisualDescendants().OfType<Button>().Where(b => (b.Content as string) is "Activer…" or "Définir…").ToList();
            Assert.NotEmpty(actions);
            Assert.All(actions, b => Assert.False(b.IsEffectivelyEnabled));
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible && b.Content as string == "Définir les décisions…");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Un_echec_de_chargement_masque_les_decisions_au_lieu_d_afficher_un_etat_suppose()
    {
        var vm = new ParametresStructureViewModel(
            new FauxEtablissement { EchecLecture = new GenieSoft.Domain.Exceptions.DomainException("Indisponible.") },
            new FauxTypesEnseignement(), new FauxCycles(), new FauxReverification(), new FauxServiceModal());
        await AttendreAsync(() => !vm.EstEnChargement);
        var vue = new ParametresDecisionsView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var reessayer = vue.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Réessayer");
            Assert.True(reessayer.IsEffectivelyVisible);
            Assert.Same(vm.ReessayerCommand, reessayer.Command);
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "Non activé");
        }
        finally { fenetre.Close(); }
    }

    // ---------- Assistant ----------

    private sealed class BancAssistant
    {
        public FauxEtablissement Etab { get; } = new();
        public FauxTypesEnseignement Types { get; } = new();
        public FauxCycles Cycles { get; } = new();
        public FauxReverification Reverif { get; } = new();
        public DecisionDefinitive College { get; } = new(CategorieDecision.Cycle, "Collège", "d", "Conséquence cycle.", cycle: CycleApi.College);
        public DecisionDefinitive General { get; } = new(CategorieDecision.TypeEnseignement, "Général", "d", "Conséquence type.", typeEnseignement: TypeEnseignementApi.General);
        public DecisionDefinitive Agrement { get; } = new(CategorieDecision.NumeroAgrement, "Numéro d'agrément", "d", "Conséquence agrément.");
        public ActivationDefinitiveViewModel Vm { get; }
        public ResultatActivationDefinitive? Ferme { get; private set; }
        public bool FermetureAppelee { get; private set; }

        public BancAssistant()
        {
            Vm = new ActivationDefinitiveViewModel([Agrement, College, General], null, Etab, Cycles, Types, Reverif);
            Vm.Rattacher(r => { FermetureAppelee = true; Ferme = r; });
        }
    }

    private static Button Bouton(Control racine, string contenu) =>
        racine.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == contenu || (contenu == "Continuer" && (b.Content as string)?.StartsWith("Continuer") == true));

    [AvaloniaFact]
    public void L_assistant_demarre_a_l_etape_choix_avec_Continuer_inactif_tant_que_rien_n_est_coche()
    {
        var banc = new BancAssistant();
        var vue = new ActivationDefinitiveView { DataContext = banc.Vm };
        var fenetre = Realiser(vue, 800, 900);
        try
        {
            var textes = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Contains("Que voulez-vous définir ?", textes);
            Assert.Contains("Étape 1 sur 3", textes);
            Assert.Contains("Collège", textes);
            Assert.Contains("Général", textes);
            Assert.Contains("Cochez au moins une décision pour continuer.", textes);

            var continuer = Bouton(vue, "Continuer");
            Assert.False(continuer.IsEffectivelyEnabled);

            banc.College.EstSelectionnee = true;
            Remesurer(fenetre);
            Assert.True(continuer.IsEffectivelyEnabled);
            Assert.Equal("Continuer (1 décision)", continuer.Content);
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "Cochez au moins une décision pour continuer.");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public void Les_champs_du_numero_d_agrement_n_apparaissent_que_lorsqu_il_est_coche_avec_une_seconde_saisie()
    {
        var banc = new BancAssistant();
        var vue = new ActivationDefinitiveView { DataContext = banc.Vm };
        var fenetre = Realiser(vue, 800, 900);
        try
        {
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<TextBox>(), t => t.IsEffectivelyVisible);

            banc.Agrement.EstSelectionnee = true;
            Remesurer(fenetre);

            Assert.Equal(2, vue.GetVisualDescendants().OfType<TextBox>().Count(t => t.IsEffectivelyVisible));
            Assert.Contains(vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Field>(), f => f.IsEffectivelyVisible && f.Label == "Saisissez-le une seconde fois");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Le_parcours_complet_Choix_Recapitulatif_Confirmation_Resultat_s_affiche_etape_par_etape()
    {
        var banc = new BancAssistant();
        var vue = new ActivationDefinitiveView { DataContext = banc.Vm };
        var fenetre = Realiser(vue, 800, 1000);
        try
        {
            banc.College.EstSelectionnee = true;
            banc.General.EstSelectionnee = true;
            Remesurer(fenetre);

            // Étape 2 : le récapitulatif nomme chaque décision et rappelle ses conséquences.
            Bouton(vue, "Continuer").Command!.Execute(null);
            Remesurer(fenetre);
            var recap = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Contains("Vérifiez avant de continuer", recap);
            Assert.Contains("Activer le cycle « Collège »", recap);
            Assert.Contains("Activer le type d'enseignement « Général »", recap);
            Assert.Contains("Conséquence cycle.", recap);
            Assert.True(Bouton(vue, "Retour").IsEffectivelyVisible);

            // Étape 3 : mot de passe + case de compréhension ; le bouton final reste inactif tant que les deux ne sont pas remplis.
            Bouton(vue, "Continuer").Command!.Execute(null);
            Remesurer(fenetre);
            var confirmer = Bouton(vue, "Activer définitivement");
            Assert.True(confirmer.IsEffectivelyVisible);
            Assert.False(confirmer.IsEffectivelyEnabled);
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<Button>(), b => (b.Content as string)?.StartsWith("Continuer") == true && b.IsEffectivelyVisible);

            var champ = vue.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "ChampMotDePasse");
            Assert.NotEqual('\0', champ.PasswordChar); // masqué par défaut

            banc.Vm.MotDePasse = "secret";
            Remesurer(fenetre);
            Assert.False(confirmer.IsEffectivelyEnabled);
            banc.Vm.ConsentementDonne = true;
            Remesurer(fenetre);
            Assert.True(confirmer.IsEffectivelyEnabled);

            // Étape 4 : résultat, un message par option.
            await banc.Vm.ConfirmerCommand.ExecuteAsync(null);
            Remesurer(fenetre);
            var resultat = vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Contains("Résultat", resultat);
            Assert.Contains("Le cycle « Collège » est maintenant actif. Cette décision est définitive.", resultat);
            Assert.Contains("Le type d'enseignement « Général » est maintenant actif. Cette décision est définitive.", resultat);
            Assert.Contains("Toutes les décisions ont été enregistrées",
                vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>().Where(b => b.IsEffectivelyVisible).Select(b => b.Text));
            Assert.True(Bouton(vue, "Terminer").IsEffectivelyVisible);
            Assert.DoesNotContain(vue.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible && b.Content as string == "Annuler");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Un_mot_de_passe_incorrect_affiche_le_message_dans_la_modale_sans_la_fermer()
    {
        var banc = new BancAssistant();
        banc.Reverif.Repondre(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 4));
        var vue = new ActivationDefinitiveView { DataContext = banc.Vm };
        var fenetre = Realiser(vue, 800, 1000);
        try
        {
            banc.College.EstSelectionnee = true;
            banc.Vm.SuivantCommand.Execute(null);
            banc.Vm.SuivantCommand.Execute(null);
            banc.Vm.MotDePasse = "mauvais";
            banc.Vm.ConsentementDonne = true;

            await banc.Vm.ConfirmerCommand.ExecuteAsync(null);
            Remesurer(fenetre);

            var bannieres = vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>().Where(b => b.IsEffectivelyVisible).Select(b => b.Text).ToList();
            Assert.Contains("Mot de passe incorrect. Il vous reste 4 essais.", bannieres);
            Assert.False(banc.FermetureAppelee);
            Assert.Empty(banc.Cycles.Activations);
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public void Echap_annule_l_assistant_sans_rien_executer()
    {
        var banc = new BancAssistant();
        var vue = new ActivationDefinitiveView { DataContext = banc.Vm };
        var fenetre = Realiser(vue, 800, 900);
        try
        {
            banc.College.EstSelectionnee = true;

            fenetre.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);

            Assert.True(banc.FermetureAppelee, "Échap devrait activer le bouton « Annuler » (IsCancel) et fermer l'assistant.");
            Assert.Null(banc.Ferme);
            Assert.Empty(banc.Cycles.Activations);
        }
        finally { fenetre.Close(); }
    }

    // ---------- Garde « modifications non enregistrées » ----------

    private sealed class EcranTest(bool aDesChangements) : IChangementsNonEnregistres
    {
        public bool ADesChangementsNonEnregistres { get; } = aDesChangements;
        public string MessageAvantDeQuitter => "Vous avez des modifications non enregistrées.";
    }

    [Fact]
    public async Task Sans_modification_en_attente_on_quitte_sans_rien_demander()
    {
        var modal = new FauxServiceModal();

        Assert.True(await GardeChangementsNonEnregistres.PeutQuitterAsync(new EcranTest(false), modal));
        Assert.True(await GardeChangementsNonEnregistres.PeutQuitterAsync(new object(), modal));
        Assert.True(await GardeChangementsNonEnregistres.PeutQuitterAsync(null, modal));
        Assert.Empty(modal.Confirmations);
    }

    [Fact]
    public async Task Avec_des_modifications_en_attente_on_demande_confirmation_avec_un_texte_clair()
    {
        var modal = new FauxServiceModal { ReponseConfirmation = true };

        var peutQuitter = await GardeChangementsNonEnregistres.PeutQuitterAsync(new EcranTest(true), modal);

        Assert.True(peutQuitter);
        var demande = Assert.Single(modal.Confirmations);
        Assert.Equal("Quitter sans enregistrer ?", demande.Titre);
        Assert.Equal("Vous avez des modifications non enregistrées.", demande.Message);
        Assert.Equal("Quitter sans enregistrer", demande.TexteConfirmer);
        Assert.Equal("Rester ici", demande.TexteAnnuler);
        Assert.True(demande.Destructif); // Entrée n'est jamais la confirmation par défaut
    }

    [Fact]
    public async Task Choisir_de_rester_conserve_l_ecran_et_donc_les_saisies()
    {
        var modal = new FauxServiceModal { ReponseConfirmation = false };

        Assert.False(await GardeChangementsNonEnregistres.PeutQuitterAsync(new EcranTest(true), modal));
    }

    [Fact]
    public async Task Une_autre_modale_deja_ouverte_empeche_de_quitter_plutot_que_de_perdre_les_saisies()
    {
        var modal = new FauxServiceModal { Echec = new InvalidOperationException("Une modal est déjà active.") };

        Assert.False(await GardeChangementsNonEnregistres.PeutQuitterAsync(new EcranTest(true), modal));
    }
}
