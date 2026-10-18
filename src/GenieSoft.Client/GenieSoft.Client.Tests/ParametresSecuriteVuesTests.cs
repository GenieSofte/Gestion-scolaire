using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Parametres;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Réalise RÉELLEMENT l'onglet « Compte et sécurité » (RAPPORT.md §102) dans une fenêtre sans affichage : le build ne garantit ni que les gabarits se résolvent à l'exécution, ni que chaque
/// bouton est relié à sa commande, ni que rien ne chevauche ni ne déborde. Les ViewModels sont testés par ailleurs ; ici on vérifie ce que la vue en fait.
/// Deux défauts observés sur l'ancien onglet servent de non-régression : le titre rogné par la description (marge négative) et le message d'échec qui sortait de l'écran.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresSecuriteVuesTests : IDisposable
{
    public ParametresSecuriteVuesTests()
    {
        SessionUtilisateur.Fermer();
    }

    public void Dispose() => SessionUtilisateur.Fermer();

    private static Window Realiser(Control vue, double largeur = 1100, double hauteur = 2200)
    {
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = new ScrollViewer { Content = vue } };
        fenetre.Show();
        Remesurer(fenetre);
        return fenetre;
    }

    private static void Remesurer(Window fenetre)
    {
        for (var i = 0; i < 3; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    private static string Contenu(TextBlock t) =>
        !string.IsNullOrEmpty(t.Text) ? t.Text : string.Concat(t.Inlines?.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text) ?? []);

    private static string[] Textes(Visual vue) =>
        vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(Contenu).ToArray();

    private static TextBlock Texte(Visual vue, string contenu) =>
        vue.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible && Contenu(t) == contenu);

    private static Button BoutonDeCommande(Visual vue, object commande) =>
        vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, commande));

    private static ChampMotDePasseView[] Champs(Visual vue) => vue.GetVisualDescendants().OfType<ChampMotDePasseView>().ToArray();

    private static readonly DateTime Maintenant = DateTime.UtcNow;

    private static async Task<(ParametresSecuriteViewModel Vm, ParametresSecuriteView Vue, Window Fenetre, FauxModaleScriptee Modale, FauxUtilisateursSecurite Utilisateurs)> CreerAsync(
        double largeur = 1100, bool compact = false, bool administrateur = true, bool avecDonnees = true)
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Moussa Traoré", administrateur ? [CodesPermission.JournalAuditConsulter, CodesPermission.AppareilConsulter] : []);

        var compte = new FauxMonCompteSecurite
        {
            Profil = new ProfilCompte(Guid.NewGuid(), "Moussa Traoré", "mtraore", "Comptable", "Complexe Scolaire Le Sahel", Maintenant.AddHours(-3)),
        };
        var appareils = new FauxAppareilsSecurite();
        var journal = new FauxJournalSecurite();
        if (avecDonnees)
        {
            appareils.Postes =
            [
                new AppareilApiDto(Guid.NewGuid(), "Poste direction", "Desktop", Maintenant.AddHours(-2), StatutLicenceAppareil.Autorise, null, false, true),
                new AppareilApiDto(Guid.NewGuid(), "DESKTOP-4F8K2L1-DIRECTION-ADJOINTE", "Desktop", null, StatutLicenceAppareil.EnAttente, Maintenant.AddHours(-10), true, false),
                new AppareilApiDto(Guid.NewGuid(), "Poste comptabilité du collège Notre-Dame de la Paix", "Desktop", Maintenant.AddDays(-9), null, null, false, false),
            ];
            journal.Entrees =
            [
                new JournalAuditEntreeApiDto(Guid.NewGuid(), Maintenant.AddMinutes(-12), "Aminata Souleymane", "modification", "frais", "GrilleTarifaire", Guid.NewGuid(),
                    "Type=Scolarité;Montant=45000", "Type=Scolarité;Montant=50000"),
                new JournalAuditEntreeApiDto(Guid.NewGuid(), Maintenant.AddHours(-3), "Moussa Traoré", "changement_mot_de_passe", "utilisateur", "Utilisateur", Guid.NewGuid(), null, "Utilisateur=mtraore"),
            ];
        }

        var modale = new FauxModaleScriptee { ReponseConfirmation = true };
        var utilisateurs = new FauxUtilisateursSecurite();
        var vm = new ParametresSecuriteViewModel(utilisateurs, appareils, compte, journal, modale);
        vm.EstCompact = compact;
        await vm.ActualiserAsync();

        var vue = new ParametresSecuriteView { DataContext = vm };
        return (vm, vue, Realiser(vue, largeur), modale, utilisateurs);
    }

    // ---------- Contenu ----------

    [AvaloniaFact]
    public async Task L_onglet_affiche_les_quatre_blocs_avec_leurs_donnees_reelles()
    {
        var (_, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            var textes = Textes(vue);

            foreach (var attendu in new[]
            {
                "Moussa Traoré", "Identifiant", "mtraore", "Rôle", "Comptable", "Établissement", "Complexe Scolaire Le Sahel", "Dernière connexion", "Se déconnecter",
                "Mot de passe", "Mettre à jour le mot de passe", "12 caractères au moins", "Différent de l'actuel", "Ne contient pas votre identifiant",
                "Postes de l'établissement", "Actualiser", "Poste direction", "Ce poste", "Autorisé", "Jamais synchronisé",
                "Journal d'audit", "Voir tout le journal", "Modification", "Mot de passe changé",
            })
            {
                Assert.Contains(attendu, textes);
            }

            Assert.Contains(textes, t => t.StartsWith("Synchronisé il y a 2 h"));
            Assert.Contains(textes, t => t.Contains("Montant :") && t.Contains("→"));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Les_postes_disent_ce_qui_cloche_en_clair()
    {
        var (_, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            var textes = Textes(vue);

            Assert.Contains(textes, t => t.StartsWith("En attente de validation (jusqu'au "));
            Assert.Contains(textes, t => t.Contains("copie de ce poste a été détectée"));
            Assert.Contains(textes, t => t.Contains("Pas de synchronisation depuis plus d'une semaine"));
            // Un poste jamais synchronisé ne se lit plus « Synchronisé le » suivi de rien.
            Assert.DoesNotContain("Synchronisé le", textes);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Sans_le_droit_de_consulter_le_journal_la_carte_l_explique_et_n_offre_ni_aperçu_ni_bouton()
    {
        var (vm, vue, fenetre, _, _) = await CreerAsync(administrateur: false);
        try
        {
            var textes = Textes(vue);

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
            Assert.Contains("Réservé aux administrateurs", textes);
            Assert.DoesNotContain("Voir tout le journal", textes);
            Assert.DoesNotContain("Mot de passe changé", textes);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Un_journal_vide_et_aucun_poste_donnent_des_etats_vides_et_non_des_listes_blanches()
    {
        var (_, vue, fenetre, _, _) = await CreerAsync(avecDonnees: false);
        try
        {
            var textes = Textes(vue);

            Assert.Contains("Aucune entrée pour le moment.", textes);
            Assert.Contains(textes, t => t.StartsWith("Aucun poste connu pour le moment"));
        }
        finally
        {
            fenetre.Close();
        }
    }

    // ---------- Câblage ----------

    [AvaloniaFact]
    public async Task Chaque_bouton_est_relie_a_sa_commande()
    {
        var (vm, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            Assert.True(BoutonDeCommande(vue, vm.MotDePasse.ChangerCommand).IsEffectivelyVisible);
            Assert.True(BoutonDeCommande(vue, vm.Compte.SeDeconnecterCommand).IsEffectivelyVisible);
            Assert.True(BoutonDeCommande(vue, vm.Postes.ActualiserCommand).IsEffectivelyVisible);
            Assert.True(BoutonDeCommande(vue, vm.Journal.VoirToutCommand).IsEffectivelyVisible);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Saisir_dans_un_champ_met_a_jour_le_viewmodel_et_les_criteres_se_cochent()
    {
        var (vm, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            var champs = Champs(vue);
            Assert.Equal(3, champs.Length);

            champs[0].GetVisualDescendants().OfType<TextBox>().Single().Text = "AncienSecret-77";
            champs[1].GetVisualDescendants().OfType<TextBox>().Single().Text = "Cartable-Bleu-2026";
            champs[2].GetVisualDescendants().OfType<TextBox>().Single().Text = "Cartable-Bleu-2026";
            Remesurer(fenetre);

            Assert.Equal("AncienSecret-77", vm.MotDePasse.MotDePasseActuel);
            Assert.Equal("Cartable-Bleu-2026", vm.MotDePasse.NouveauMotDePasse);
            Assert.Equal("Cartable-Bleu-2026", vm.MotDePasse.ConfirmationNouveauMotDePasse);

            var satisfaits = vue.GetVisualDescendants().OfType<TextBlock>().Count(t => t.IsEffectivelyVisible && t.Classes.Contains("critere") && t.Classes.Contains("ok"));
            Assert.Equal(4, satisfaits);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_champ_est_masque_par_defaut_et_l_oeil_l_affiche_puis_le_masque_a_nouveau()
    {
        var (_, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            var champ = Champs(vue)[0];
            var saisie = champ.GetVisualDescendants().OfType<TextBox>().Single();
            var oeil = champ.GetVisualDescendants().OfType<Button>().Single();

            Assert.NotEqual('\0', saisie.PasswordChar);

            oeil.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Remesurer(fenetre);
            Assert.Equal('\0', saisie.PasswordChar);

            oeil.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Remesurer(fenetre);
            Assert.NotEqual('\0', saisie.PasswordChar);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task L_erreur_d_un_champ_s_affiche_sous_ce_champ()
    {
        var (vm, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            vm.MotDePasse.NouveauMotDePasseErreur = "Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 5).";
            Remesurer(fenetre);

            var erreur = Texte(vue, "Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 5).");
            var champ = Champs(vue)[1];
            var basDuChamp = champ.TranslatePoint(new Point(0, champ.Bounds.Height), fenetre)!.Value.Y;
            var hautDeLErreur = erreur.TranslatePoint(new Point(0, 0), fenetre)!.Value.Y;
            Assert.True(hautDeLErreur >= champ.TranslatePoint(new Point(0, 0), fenetre)!.Value.Y, "L'erreur doit se trouver DANS le champ, sous la saisie.");
            Assert.True(hautDeLErreur < basDuChamp + 1);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_resultat_du_changement_s_affiche_dans_un_bandeau_sous_le_bouton_jamais_a_cote()
    {
        var (vm, vue, fenetre, modale, utilisateurs) = await CreerAsync();
        try
        {
            vm.MotDePasse.MotDePasseActuel = "AncienSecret-77";
            vm.MotDePasse.NouveauMotDePasse = "Cartable-Bleu-2026";
            vm.MotDePasse.ConfirmationNouveauMotDePasse = "Cartable-Bleu-2026";

            await vm.MotDePasse.ChangerCommand.ExecuteAsync(null);
            Remesurer(fenetre);

            Assert.Single(modale.Confirmations);
            Assert.Equal("Cartable-Bleu-2026", utilisateurs.DerniereDemande?.NouveauMotDePasse);

            var bouton = BoutonDeCommande(vue, vm.MotDePasse.ChangerCommand);
            var succes = Texte(vue, ChangementMotDePasseViewModel.MessageReussite);
            var hautDuMessage = succes.TranslatePoint(new Point(0, 0), fenetre)!.Value.Y;
            var basDuBouton = bouton.TranslatePoint(new Point(0, bouton.Bounds.Height), fenetre)!.Value.Y;
            Assert.True(hautDuMessage >= basDuBouton - 0.5, $"Le message ({hautDuMessage:F0} px) doit être SOUS le bouton (bas à {basDuBouton:F0} px).");
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Un_echec_long_reste_entierement_dans_la_fenetre_a_toutes_les_largeurs()
    {
        foreach (var (largeur, compact) in new[] { (1100d, false), (420d, true) })
        {
            var (vm, vue, fenetre, _, _) = await CreerAsync(largeur, compact);
            try
            {
                var message = "Le mot de passe actuel est incorrect. Il vous reste 3 essais avant un blocage de 15 minutes. Si vous l'avez oublié, demandez à un administrateur de le réinitialiser.";
                vm.MotDePasse.MessageErreur = message;
                Remesurer(fenetre);

                var texte = Texte(vue, message);
                var droite = texte.TranslatePoint(new Point(texte.Bounds.Width, 0), fenetre)!.Value.X;
                Assert.True(droite <= largeur + 0.5, $"Le message d'échec dépasse à droite de la fenêtre ({largeur} px) : {droite:F0} px.");
                if (compact)
                {
                    Assert.True(texte.Bounds.Height > 30, "Sur écran étroit, un message long passe à la ligne (il tenait sur une seule ligne coupée).");
                }
            }
            finally
            {
                fenetre.Close();
            }
        }
    }

    // ---------- Mise en page ----------

    [AvaloniaFact]
    public async Task Les_titres_ne_sont_plus_rognes_par_leur_description()
    {
        var (_, vue, fenetre, _, _) = await CreerAsync();
        try
        {
            foreach (var (titre, description) in new[]
            {
                ("Mot de passe", "Choisissez un mot de passe que vous êtes seul à connaître. Il vaut pour votre compte sur tous les postes de l'établissement."),
                ("Journal d'audit", "Qui a fait quoi et quand : modifications de paramètres, gestion des comptes, mots de passe. Strictement en lecture seule — personne ne peut le modifier ni l'effacer, pas même un administrateur."),
            })
            {
                var haut = vue.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible && Contenu(t) == titre && t.Classes.Contains("card-title"));
                var desc = Texte(vue, description);
                var basDuTitre = haut.TranslatePoint(new Point(0, haut.Bounds.Height), fenetre)!.Value.Y;
                var hautDeLaDescription = desc.TranslatePoint(new Point(0, 0), fenetre)!.Value.Y;
                Assert.True(hautDeLaDescription >= basDuTitre - 0.5, $"« {titre} » : la description ({hautDeLaDescription:F1}) chevauche le titre (bas à {basDuTitre:F1}).");
            }

            var titrePostes = vue.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible && Contenu(t) == "Postes de l'établissement");
            var aide = vue.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible && Contenu(t).StartsWith("Les postes de l'établissement dont"));
            Assert.True(aide.TranslatePoint(new Point(0, 0), fenetre)!.Value.Y >= titrePostes.TranslatePoint(new Point(0, titrePostes.Bounds.Height), fenetre)!.Value.Y - 0.5);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Les_champs_de_mot_de_passe_font_400_px_sur_grand_ecran_et_toute_la_largeur_sur_ecran_etroit()
    {
        var (_, large, fenetreLarge, _, _) = await CreerAsync(1100, compact: false);
        var (_, etroite, fenetreEtroite, _, _) = await CreerAsync(420, compact: true);
        try
        {
            Assert.All(Champs(large), c => Assert.Equal(400, c.Bounds.Width, 0.5));

            var disponible = etroite.Bounds.Width;
            Assert.All(Champs(etroite), c => Assert.True(c.Bounds.Width > 300 && c.Bounds.Width <= disponible + 0.5, $"Champ de {c.Bounds.Width:F0} px dans {disponible:F0} px disponibles."));
        }
        finally
        {
            fenetreLarge.Close();
            fenetreEtroite.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1100, false)]
    [InlineData(760, false)]
    [InlineData(420, true)]
    [InlineData(360, true)]
    public async Task Aucun_texte_ne_deborde_de_la_fenetre_a_aucune_largeur(double largeur, bool compact)
    {
        var (vm, vue, fenetre, _, _) = await CreerAsync(largeur, compact);
        try
        {
            vm.MotDePasse.NouveauMotDePasseErreur = "Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 5).";
            vm.MotDePasse.MessageErreur = "Le mot de passe actuel est incorrect. Il vous reste 3 essais avant un blocage de 15 minutes.";
            Remesurer(fenetre);

            foreach (var texte in vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible))
            {
                var droite = texte.TranslatePoint(new Point(texte.Bounds.Width, 0), fenetre);
                Assert.True(droite is { } p && p.X <= largeur + 0.5, $"Le texte « {Contenu(texte)} » ({largeur} px) dépasse à droite de la fenêtre : {droite?.X:F0} px.");
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Les_quatre_faits_du_compte_passent_sur_une_colonne_sur_ecran_etroit()
    {
        var (_, large, fenetreLarge, _, _) = await CreerAsync(1100, compact: false);
        var (_, etroite, fenetreEtroite, _, _) = await CreerAsync(420, compact: true);
        try
        {
            double X(Visual vue, Window f, string texte) => Texte(vue, texte).TranslatePoint(new Point(0, 0), f)!.Value.X;

            Assert.True(X(large, fenetreLarge, "Rôle") > X(large, fenetreLarge, "Identifiant") + 50, "Sur grand écran, Identifiant et Rôle sont côte à côte.");
            Assert.Equal(X(etroite, fenetreEtroite, "Identifiant"), X(etroite, fenetreEtroite, "Rôle"), 0.5);
        }
        finally
        {
            fenetreLarge.Close();
            fenetreEtroite.Close();
        }
    }

    // ---------- Intégration dans l'écran Paramètres ----------

    /// <summary>L'écran Paramètres entier, construit avec le ViewModel de test de <see cref="ParametresViewModelTests"/> (doublures de tous les services).</summary>
    private static ParametresViewModel CreerParametres()
    {
        var creer = typeof(ParametresViewModelTests).GetMethod("CreerViewModel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var tuple = creer.Invoke(null, null)!;
        return (ParametresViewModel)tuple.GetType().GetField("Item1")!.GetValue(tuple)!;
    }

    [AvaloniaFact]
    public async Task Le_groupe_de_navigation_ne_dit_plus_ce_poste_pour_un_compte_valable_sur_tous_les_postes()
    {
        // Ce test vérifie le libellé du groupe de nav ("Postes de l'établissement" vs "Ce
        // poste"), piloté par AppareilConsulter (PostesViewModel.AideTexte). JournalAuditConsulter
        // est accordé en plus uniquement pour atteindre l'onglet Sécurité du tout (garde-fou
        // OngletVisibleSecurite, 2026-10-17, sous-projet 1 du masquage d'écrans sensibles) — sans
        // rapport avec ce que ce test vérifie.
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Moussa Traoré", [CodesPermission.JournalAuditConsulter, CodesPermission.AppareilConsulter]);
        var vm = CreerParametres();
        vm.SelectionnerOngletCommand.Execute("securite");
        var vue = new ParametresView { DataContext = vm };
        var fenetre = Realiser(vue, 1366);
        try
        {
            await Task.Delay(300);
            Remesurer(fenetre);

            var textes = Textes(vue);
            Assert.Contains("Mon espace", textes);
            Assert.DoesNotContain("Ce poste", textes);
            Assert.Contains(textes, t => t == "Postes de l'établissement");
            Assert.Contains("Mettre à jour le mot de passe", textes);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Sur_ecran_etroit_l_onglet_actif_est_ramene_dans_la_barre_de_navigation_visible()
    {
        // Les 5 permissions "Consulter" des 5 onglets (2026-10-17, sous-projet 1 du masquage
        // d'écrans sensibles) : ce test porte sur le défilement de la barre compacte vers l'onglet
        // actif, donc sur SA POSITION PARMI LES 5 — lui donner seulement JournalAuditConsulter
        // masquerait Identité/Académique/Frais et rendrait Sécurité trivialement visible (1ᵉʳ
        // bouton de la barre), sans jamais exercer le défilement que ce test prétend vérifier.
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Moussa Traoré",
        [
            CodesPermission.EtablissementConsulter, CodesPermission.AnneeScolaireConsulter,
            CodesPermission.GrilleTarifaireConsulter, CodesPermission.JournalAuditConsulter,
        ]);
        var vm = CreerParametres();
        var vue = new ParametresView { DataContext = vm };
        var fenetre = Realiser(vue, 420, 1200);
        try
        {
            vm.SelectionnerOngletCommand.Execute("securite");
            await Task.Delay(300);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Remesurer(fenetre);

            var barre = vue.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Name == "BarreOngletsCompacte");
            var actif = barre.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("selected"));
            var gauche = actif.TranslatePoint(new Point(0, 0), barre)!.Value.X;
            var droite = actif.TranslatePoint(new Point(actif.Bounds.Width, 0), barre)!.Value.X;

            Assert.Equal("Compte et sécurité", Textes(actif).Single());
            Assert.True(gauche >= -0.5 && droite <= barre.Viewport.Width + 0.5,
                $"L'onglet actif doit être visible : de {gauche:F0} à {droite:F0} px dans une barre de {barre.Viewport.Width:F0} px.");
        }
        finally
        {
            fenetre.Close();
        }
    }
}
