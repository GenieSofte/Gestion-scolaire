using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Client.Views.JournalAudit;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Réalise RÉELLEMENT la page « Journal d'audit » (RAPPORT.md §102, lot 1C) dans une fenêtre sans affichage. Défauts observés sur l'ancienne page, devenus non-régressions :
/// colonnes qui ne s'alignent pas entre l'en-tête et les lignes, colonne Horodatage qui disparaissait sur écran étroit, trois compteurs contradictoires, filtres décoratifs.</summary>
[Collection("État applicatif statique séquentiel")]
public class JournalAuditVuesTests : IDisposable
{
    public JournalAuditVuesTests()
    {
        SessionUtilisateur.Fermer();
        ContexteParametres.OngletInitial = null;
    }

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ContexteParametres.OngletInitial = null;
    }

    private static readonly DateTime Maintenant = DateTime.UtcNow;

    private static string Contenu(TextBlock t) =>
        !string.IsNullOrEmpty(t.Text) ? t.Text : string.Concat(t.Inlines?.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text) ?? []);

    private static string[] Textes(Visual vue) =>
        vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(Contenu).ToArray();

    private static void Remesurer(Window fenetre)
    {
        for (var i = 0; i < 3; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    private static JournalAuditEntreeApiDto Entree(string auteur, string action, string module, string entite, string? anciennes, string? nouvelles, TimeSpan il_y_a) =>
        new(Guid.NewGuid(), Maintenant - il_y_a, auteur, action, module, entite, Guid.NewGuid(), anciennes, nouvelles);

    private static FauxJournalSecurite JournalRealiste() => new()
    {
        Entrees =
        [
            Entree("Aminata Souleymane", "modification", "frais", "GrilleTarifaire", "Type=Scolarité;Montant=45000", "Type=Scolarité;Montant=50000", TimeSpan.FromMinutes(12)),
            Entree("Aminata Souleymane", "creation", "frais", "TypeFrais", null, "Nom=Cantine", TimeSpan.FromMinutes(40)),
            Entree("Moussa Traoré", "changement_mot_de_passe", "utilisateur", "Utilisateur", null, "Utilisateur=mtraore", TimeSpan.FromHours(3)),
            Entree("Aminata Souleymane", "activation_cycle", "etablissement", "EtablissementCycleActif", null, "Cycle=College", TimeSpan.FromDays(1)),
            Entree("Utilisateur inconnu", "archivage", "academique", "PeriodeNotation", "Nom=Trimestre 1", null, TimeSpan.FromDays(2)),
            Entree("Moussa Traoré", "creation", "paiement", "Paiement", null, null, TimeSpan.FromDays(6)),
        ],
        Options = new OptionsFiltreJournal([new AuteurJournal(Guid.NewGuid(), "Aminata Souleymane"), new AuteurJournal(Guid.NewGuid(), "Moussa Traoré")], ["frais", "utilisateur"], ["creation", "modification"]),
    };

    private static async Task<(JournalAuditViewModel Vm, JournalAuditView Vue, Window Fenetre, FauxJournalSecurite Journal)> CreerAsync(
        double largeur = 1366, FauxJournalSecurite? journal = null, bool administrateur = true)
    {
        // La vue crée son propre ViewModel par défaut (via le conteneur) : on la construit SANS session, il se refuse aussitôt, puis on lui donne celui du test.
        SessionUtilisateur.Fermer();
        var vue = new JournalAuditView();

        if (administrateur)
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.JournalAuditConsulter]);
        }
        else
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        }

        journal ??= JournalRealiste();
        var vm = new JournalAuditViewModel(journal);
        vue.DataContext = vm;

        var fenetre = new Window { Width = largeur, Height = 1800, Content = vue };
        fenetre.Show();
        for (var i = 0; i < 300 && vm.EstChargement && journal.Retenir is null; i++)
        {
            await Task.Delay(10);
        }

        Remesurer(fenetre);
        return (vm, vue, fenetre, journal);
    }

    private static double X(Visual visuel, Window fenetre) => visuel.TranslatePoint(new Point(0, 0), fenetre)!.Value.X;

    // ---------- Contenu ----------

    [AvaloniaFact]
    public async Task La_page_affiche_des_libelles_lisibles_et_un_seul_compteur_exact()
    {
        var (_, vue, fenetre, _) = await CreerAsync();
        try
        {
            var textes = Textes(vue);

            foreach (var attendu in new[]
            {
                "Journal d'audit", "Lecture seule", "6 entrées", "1–6 sur 6 entrées", "Date", "Utilisateur", "Action", "Module", "Détail",
                "Modification", "Création", "Mot de passe changé", "Cycle activé", "Archivage", "Frais de scolarité", "Utilisateurs", "Académique", "Paiements",
                "Aminata Souleymane", "Utilisateur inconnu", "Tarif", "Compte utilisateur", "Retour aux paramètres",
            })
            {
                Assert.Contains(attendu, textes);
            }

            Assert.Contains(textes, t => t.Contains("Montant :") && t.Contains("→"));
            // Les codes bruts et les compteurs en dur ont disparu.
            foreach (var interdit in new[] { "changement_mot_de_passe", "activation_cycle", "etablissement", "GrilleTarifaire", "9 entrées sur les 7 derniers jours", "9" })
            {
                Assert.DoesNotContain(interdit, textes);
            }

            Assert.Single(textes, t => t.Contains("entrées") && t.Contains("sur"));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_badge_de_chaque_ligne_a_la_couleur_de_la_nature_de_l_action()
    {
        var (_, vue, fenetre, _) = await CreerAsync();
        try
        {
            var badges = vue.GetVisualDescendants().OfType<Badge>().Where(b => b.IsEffectivelyVisible).ToList();

            Assert.Equal(6, badges.Count);
            Assert.Contains(badges, b => b.Classes.Contains("success"));
            Assert.Contains(badges, b => b.Classes.Contains("info"));
            Assert.Contains(badges, b => b.Classes.Contains("warn"));
            Assert.Equal(1, badges.Count(b => b.Classes.Contains("warn")));
        }
        finally
        {
            fenetre.Close();
        }
    }

    // ---------- Mise en page ----------

    [AvaloniaFact]
    public async Task Les_colonnes_du_tableau_s_alignent_entre_l_en_tete_et_toutes_les_lignes()
    {
        var (_, vue, fenetre, _) = await CreerAsync(1366);
        try
        {
            var badges = vue.GetVisualDescendants().OfType<Badge>().Where(b => b.IsEffectivelyVisible).ToList();
            // Les étiquettes des filtres (« Action », « Module ») précèdent le tableau dans l'arbre : les en-têtes sont les DERNIERS textes de même contenu.
            var enTeteAction = vue.GetVisualDescendants().OfType<TextBlock>().Last(t => t.IsEffectivelyVisible && Contenu(t) == "Action");
            var enTeteModule = vue.GetVisualDescendants().OfType<TextBlock>().Last(t => t.IsEffectivelyVisible && Contenu(t) == "Module");
            var modules = new[] { "Frais de scolarité", "Utilisateurs", "Établissement", "Académique", "Paiements" };
            var colonnesModule = vue.GetVisualDescendants().OfType<TextBlock>()
                .Where(t => t.IsEffectivelyVisible && modules.Contains(Contenu(t)) && !t.Classes.Contains("xs")).ToList();

            // Avant : l'abscisse du badge « Action » changeait d'une ligne à l'autre (celle de la date et du nom poussaient les colonnes).
            Assert.Single(badges.Select(b => Math.Round(X(b, fenetre), 1)).Distinct());
            Assert.Equal(X(enTeteAction, fenetre), X(badges[0], fenetre), 0.5);
            Assert.Single(colonnesModule.Select(t => Math.Round(X(t, fenetre), 1)).Distinct());
            Assert.Equal(X(enTeteModule, fenetre), X(colonnesModule[0], fenetre), 0.5);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Sur_ecran_etroit_chaque_entree_est_une_carte_avec_sa_date_et_rien_n_est_rogne()
    {
        var (vm, vue, fenetre, _) = await CreerAsync(520);
        try
        {
            Assert.True(vm.EstCompact);
            var textes = Textes(vue);

            // La colonne « Horodatage » disparaissait entièrement ; la date est maintenant sur chaque carte.
            Assert.Equal(6, textes.Count(t => t.StartsWith("Aujourd'hui") || t.StartsWith("Hier") || System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2}/\d{2}/\d{4}")));
            Assert.Contains("Trier par", textes);
            Assert.DoesNotContain("Détail", textes);
            Assert.Equal(6, vue.GetVisualDescendants().OfType<Border>().Count(b => b.IsEffectivelyVisible && b.Classes.Contains("card")));

            foreach (var texte in vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible))
            {
                var droite = texte.TranslatePoint(new Point(texte.Bounds.Width, 0), fenetre)!.Value.X;
                Assert.True(droite <= 520.5, $"« {Contenu(texte)} » dépasse à droite : {droite:F0} px.");
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1366)]
    [InlineData(1000)]
    [InlineData(700)]
    [InlineData(420)]
    public async Task Aucun_texte_ne_deborde_de_la_fenetre_a_aucune_largeur(double largeur)
    {
        var (_, vue, fenetre, _) = await CreerAsync(largeur);
        try
        {
            foreach (var texte in vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible))
            {
                var droite = texte.TranslatePoint(new Point(texte.Bounds.Width, 0), fenetre)!.Value.X;
                Assert.True(droite <= largeur + 0.5, $"« {Contenu(texte)} » ({largeur} px) dépasse à droite : {droite:F0} px.");
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_tableau_ne_s_affiche_qu_a_partir_de_920_px_de_large()
    {
        var (_, large, fenetreLarge, _) = await CreerAsync(1100);
        var (_, etroite, fenetreEtroite, _) = await CreerAsync(880);
        try
        {
            Assert.Contains("Détail", Textes(large));
            Assert.DoesNotContain("Détail", Textes(etroite));
        }
        finally
        {
            fenetreLarge.Close();
            fenetreEtroite.Close();
        }
    }

    // ---------- Filtres réels ----------

    [AvaloniaFact]
    public async Task Taper_dans_la_recherche_relit_le_journal_avec_ce_terme()
    {
        var (vm, vue, fenetre, journal) = await CreerAsync();
        try
        {
            var champ = vue.GetVisualDescendants().OfType<TextBox>().First(t => AutomationProperties.GetName(t) == "Rechercher dans le journal d'audit");
            var avant = journal.Appels.Count;

            champ.Text = "mot de passe";
            for (var i = 0; i < 300 && journal.Appels.Count == avant; i++) await Task.Delay(10);
            Remesurer(fenetre);

            Assert.Equal("mot de passe", vm.TermeRecherche);
            Assert.Equal("mot de passe", journal.Appels[^1].Filtre.Texte);
            Assert.Contains(Textes(vue), t => t == "Recherche : « mot de passe »");
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Les_listes_de_filtres_proposent_ce_que_le_journal_contient_et_un_choix_relit()
    {
        var (vm, vue, fenetre, journal) = await CreerAsync();
        try
        {
            var listes = vue.GetVisualDescendants().OfType<ComboBox>().ToList();
            Assert.Equal(4, listes.Count);
            Assert.Equal(["Toutes les dates", "Aujourd'hui", "7 derniers jours", "30 derniers jours"], vm.ChoixPeriodes.Select(c => c.Libelle));

            vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "utilisateur");
            for (var i = 0; i < 300 && journal.Appels.Count < 2; i++) await Task.Delay(10);
            Remesurer(fenetre);

            Assert.Equal("utilisateur", journal.Appels[^1].Filtre.Module);
            Assert.Contains("Module : Utilisateurs", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task La_croix_d_une_pastille_retire_vraiment_le_filtre()
    {
        var (vm, vue, fenetre, journal) = await CreerAsync();
        try
        {
            vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
            for (var i = 0; i < 300 && journal.Appels.Count < 2; i++) await Task.Delay(10);
            Remesurer(fenetre);

            var pastille = vue.GetVisualDescendants().OfType<Chip>().Single(c => c.IsEffectivelyVisible);
            var croix = pastille.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_Retirer");
            croix.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for (var i = 0; i < 300 && journal.Appels.Count < 3; i++) await Task.Delay(10);
            Remesurer(fenetre);

            Assert.Null(vm.ModuleChoisi!.Valeur);
            Assert.Null(journal.Appels[^1].Filtre.Module);
            Assert.Empty(vue.GetVisualDescendants().OfType<Chip>().Where(c => c.IsEffectivelyVisible));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Les_en_tetes_de_tri_sont_des_boutons_relies_et_le_tri_est_transmis()
    {
        var (vm, vue, fenetre, journal) = await CreerAsync();
        try
        {
            var parDate = vue.GetVisualDescendants().OfType<Button>().First(b => ReferenceEquals(b.Command, vm.TrierParDateCommand) && b.IsEffectivelyVisible);
            var parUtilisateur = vue.GetVisualDescendants().OfType<Button>().First(b => ReferenceEquals(b.Command, vm.TrierParUtilisateurCommand) && b.IsEffectivelyVisible);

            parUtilisateur.Command!.Execute(null);
            for (var i = 0; i < 300 && journal.Appels.Count < 2; i++) await Task.Delay(10);

            Assert.True(journal.Appels[^1].Filtre.TriParUtilisateur);
            Assert.NotNull(parDate);
        }
        finally
        {
            fenetre.Close();
        }
    }

    // ---------- États ----------

    [AvaloniaFact]
    public async Task Pendant_le_chargement_la_page_le_dit_au_lieu_d_afficher_zero_entree()
    {
        var journal = JournalRealiste();
        journal.Retenir = new TaskCompletionSource();
        var (_, vue, fenetre, _) = await CreerAsync(journal: journal);
        try
        {
            var textes = Textes(vue);

            Assert.Contains("Chargement du journal…", textes);
            Assert.Contains("Chargement…", textes);
            Assert.DoesNotContain("0 entrées", textes);
        }
        finally
        {
            journal.Retenir.SetResult();
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Un_journal_vide_dit_qu_il_est_vide_et_un_filtre_sans_resultat_propose_de_reinitialiser()
    {
        var (vm, vue, fenetre, journal) = await CreerAsync(journal: new FauxJournalSecurite { Options = new OptionsFiltreJournal([], ["frais"], []) });
        try
        {
            Assert.Contains(Textes(vue), t => t.StartsWith("Le journal est vide"));
            Assert.DoesNotContain("Réinitialiser les filtres", Textes(vue));

            vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
            for (var i = 0; i < 300 && journal.Appels.Count < 2; i++) await Task.Delay(10);
            Remesurer(fenetre);

            Assert.Contains(Textes(vue), t => t.StartsWith("Aucune entrée ne correspond à ces critères."));
            Assert.Contains("Réinitialiser les filtres", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Une_panne_de_lecture_affiche_un_message_clair_et_un_bouton_reessayer_sans_tableau_vide()
    {
        var journal = JournalRealiste();
        journal.Echec = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");
        var (vm, vue, fenetre, _) = await CreerAsync(journal: journal);
        try
        {
            var textes = Textes(vue);

            Assert.Contains("Chargement impossible", textes);
            Assert.Contains("Le journal n'a pas pu être chargé. Vos données restent sur ce poste ; réessayez.", textes);
            Assert.Contains("Réessayer", textes);
            Assert.DoesNotContain(textes, t => t.Contains("SQLite"));
            Assert.DoesNotContain("Rechercher", textes);

            journal.Echec = null;
            vm.ReessayerCommand.Execute(null);
            for (var i = 0; i < 300 && vm.AUneErreur; i++) await Task.Delay(10);
            Remesurer(fenetre);

            Assert.Contains("Aminata Souleymane", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Sans_le_droit_de_consulter_la_page_dit_que_c_est_reserve_et_n_affiche_aucun_filtre()
    {
        var (_, vue, fenetre, journal) = await CreerAsync(administrateur: false);
        try
        {
            var textes = Textes(vue);

            Assert.Contains("Accès réservé", textes);
            Assert.Contains("Le journal d'audit est réservé aux administrateurs.", textes);
            Assert.DoesNotContain("Rechercher", textes);
            Assert.DoesNotContain("Aminata Souleymane", textes);
            Assert.Empty(journal.Appels);
        }
        finally
        {
            fenetre.Close();
        }
    }

    // ---------- Pagination et navigation ----------

    [AvaloniaFact]
    public async Task La_pagination_s_affiche_et_ses_boutons_sont_relies()
    {
        var journal = JournalRealiste();
        journal.Total = 120;
        var (vm, vue, fenetre, _) = await CreerAsync(journal: journal);
        try
        {
            var textes = Textes(vue);
            Assert.Contains("1–50 sur 120 entrées", textes);
            Assert.Contains("Page 1 sur 3", textes);
            Assert.Contains("Précédent", textes);
            Assert.Contains("Suivant", textes);

            var suivant = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.PageSuivanteCommand));
            Assert.True(suivant.IsEffectivelyEnabled);
            var precedent = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.PagePrecedenteCommand));
            Assert.False(precedent.IsEffectivelyEnabled);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_bouton_retour_et_le_fil_d_ariane_ramenent_a_l_onglet_compte_et_securite()
    {
        var (vm, vue, fenetre, _) = await CreerAsync();
        try
        {
            string? cle = null;
            vm.NavigationDemandee += (_, c) => cle = c;

            var retour = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.RetourCommand));
            retour.Command!.Execute(null);

            Assert.Equal("parametres", cle);
            Assert.Equal("securite", ContexteParametres.OngletInitial);

            // Le maillon « Paramètres » du fil d'Ariane n'était pas cliquable : il l'est maintenant.
            ContexteParametres.OngletInitial = null;
            cle = null;
            var fil = vue.GetVisualDescendants().OfType<Breadcrumb>().Single();
            var maillon = fil.GetVisualDescendants().OfType<Border>().First(b => b.Classes.Contains("lien"));
            var centre = maillon.TranslatePoint(new Point(maillon.Bounds.Width / 2, maillon.Bounds.Height / 2), fenetre)!.Value;
            fenetre.MouseDown(centre, MouseButton.Left);
            fenetre.MouseUp(centre, MouseButton.Left);

            Assert.Equal("parametres", cle);
            Assert.Equal("securite", ContexteParametres.OngletInitial);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task La_page_reste_en_lecture_seule_aucun_bouton_d_export_ni_de_modification()
    {
        var (_, vue, fenetre, _) = await CreerAsync();
        try
        {
            var libelles = vue.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible)
                .Select(b => string.Concat(b.GetVisualDescendants().OfType<TextBlock>().Select(Contenu)) + b.Content).ToList();

            Assert.DoesNotContain(libelles, l => l.Contains("Export", StringComparison.OrdinalIgnoreCase) || l.Contains("Supprimer", StringComparison.OrdinalIgnoreCase)
                || l.Contains("Modifier", StringComparison.OrdinalIgnoreCase) || l.Contains("Purger", StringComparison.OrdinalIgnoreCase));
            Assert.Contains("Ce journal n'est jamais modifiable, par personne, pas même par un administrateur.", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }
}
