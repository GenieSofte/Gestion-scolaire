using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Parametres;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Réalise RÉELLEMENT l'onglet « Frais de scolarité » (RAPPORT.md §100, Phase 1) dans une fenêtre sans affichage : le build ne garantit ni que les gabarits
/// se résolvent à l'exécution, ni que chaque case est reliée à ses commandes, ni que rien ne déborde sur un écran étroit. Les ViewModels sont testés par ailleurs ;
/// ici on vérifie ce que la vue en fait.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresFraisVuesTests : IDisposable
{
    public ParametresFraisVuesTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static string F(decimal montant) => MontantsFcfa.Formater(montant);

    private static Window Realiser(Control vue, double largeur = 1100, double hauteur = 1700)
    {
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = vue };
        fenetre.Show();
        Remesurer(fenetre);
        return fenetre;
    }

    private static void Remesurer(Window fenetre)
    {
        // Deux passes : les ItemsControl réalisent leurs conteneurs, puis les mesurent.
        for (var i = 0; i < 2; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    private static string Contenu(TextBlock t) =>
        !string.IsNullOrEmpty(t.Text) ? t.Text : string.Concat(t.Inlines?.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text) ?? []);

    private static string[] Textes(Visual vue) =>
        vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(Contenu).ToArray();

    private static async Task<(CadreFrais Cadre, ParametresFraisViewModel Vm, ParametresFraisView Vue, Window Fenetre)> CreerAsync(
        double largeur = 1100, bool compact = false, Action<CadreFrais>? preparer = null)
    {
        var cadre = CadreFrais.AvecDonnees();
        preparer?.Invoke(cadre);
        var vm = cadre.CreerConteneur();
        await vm.Tarifs.ChargerAsync();
        await vm.Types.ChargerAsync();
        await vm.Periodes.ChargerAsync();
        vm.EstCompact = compact;

        var vue = new ParametresFraisView { DataContext = vm };
        return (cadre, vm, vue, Realiser(vue, largeur));
    }

    private static Button BoutonDeCommande(Visual vue, object commande) =>
        // Une case porte deux boutons « commencer » (« + » si vide, le montant si remplie) : seul le visible compte.
        vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, commande) && b.IsVisible
            && b.GetVisualAncestors().OfType<Control>().All(a => a.IsVisible));

    private static CelluleTarif Cellule(TarifsViewModel vm, string niveau, string type) =>
        vm.Lignes.Single(l => l.NiveauNom == niveau).Cellules.Single(c => c.TypeNom == type);

    // ---------- La matrice ----------

    [AvaloniaFact]
    public async Task La_matrice_affiche_les_niveaux_les_types_les_periodes_et_les_montants()
    {
        var (_, _, vue, fenetre) = await CreerAsync(preparer: c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        try
        {
            var textes = Textes(vue);

            Assert.Contains("Tarifs par niveau", textes);
            foreach (var attendu in new[] { "CP", "5ème", "6ème", "Seconde", "Inscription", "Scolarité", "Annuel", "Trimestre 1", F(45000m), "+" })
            {
                Assert.Contains(attendu, textes);
            }

            Assert.Contains("Appliquer à tous", textes);
            Assert.Contains("Niveau", textes);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task La_barre_de_sous_onglets_nomme_les_trois_sections_et_la_selection_change_la_section_visible()
    {
        var (_, vm, vue, fenetre) = await CreerAsync();
        try
        {
            var onglets = vue.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("sous-onglet")).ToList();
            Assert.Equal(["Tarifs", "Types de frais", "Rythmes de paiement"], onglets.Select(b => Contenu((TextBlock)b.Content!)));

            Assert.Contains("Tarifs par niveau", Textes(vue));
            Assert.DoesNotContain("Ajouter un type de frais", Textes(vue));

            onglets[1].Command!.Execute(onglets[1].CommandParameter);
            Remesurer(fenetre);

            Assert.True(vm.SectionEstTypes);
            Assert.Contains("Ajouter un type de frais", Textes(vue));
            Assert.DoesNotContain("Tarifs par niveau", Textes(vue));

            onglets[2].Command!.Execute(onglets[2].CommandParameter);
            Remesurer(fenetre);

            Assert.Contains("Ajouter une période", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Cliquer_une_case_ouvre_la_saisie_prerempli_avec_le_montant_actuel()
    {
        var (_, vm, vue, fenetre) = await CreerAsync(preparer: c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        try
        {
            var cellule = Cellule(vm.Tarifs, "6ème", "Scolarité");
            var bouton = BoutonDeCommande(vue, cellule.CommencerCommand);
            Assert.True(bouton.IsEffectivelyVisible);
            Assert.True(bouton.IsEffectivelyEnabled);
            Assert.Equal(cellule.NomAccessible, Avalonia.Automation.AutomationProperties.GetName(bouton));

            bouton.Command!.Execute(null);
            Remesurer(fenetre);

            Assert.True(cellule.EstEnEdition);
            var champ = vue.GetVisualDescendants().OfType<TextBox>().Single(t => t.IsEffectivelyVisible);
            Assert.Equal("45000", champ.Text);
            Assert.False(bouton.IsEffectivelyVisible);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Les_boutons_valider_annuler_et_retirer_d_une_case_ouverte_sont_relies_a_ses_commandes()
    {
        var (cadre, vm, vue, fenetre) = await CreerAsync(preparer: c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        try
        {
            var cellule = Cellule(vm.Tarifs, "6ème", "Scolarité");
            // Finances, Travail 2b : la petite croix de retrait est sur la case remplie, hors saisie.
            Assert.True(BoutonDeCommande(vue, cellule.RetirerCommand).IsEffectivelyVisible);
            cellule.CommencerCommand.Execute(null);
            Remesurer(fenetre);

            var valider = BoutonDeCommande(vue, cellule.ValiderCommand);
            var annuler = BoutonDeCommande(vue, cellule.AnnulerCommand);
            Assert.True(valider.IsEffectivelyVisible);
            Assert.True(annuler.IsEffectivelyVisible);
            Assert.Equal("Enregistrer ce montant", Avalonia.Automation.AutomationProperties.GetName(valider));

            cellule.Brouillon = "60 000";
            valider.Command!.Execute(null);
            for (var i = 0; i < 100 && cadre.Grilles.Modifications.Count == 0; i++)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
            }

            Assert.Equal(60000m, Assert.Single(cadre.Grilles.Modifications).Montant);
            Assert.Equal(F(60000m), Cellule(vm.Tarifs, "6ème", "Scolarité").MontantTexte);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Une_case_ouverte_avec_un_avertissement_ne_decale_ni_n_elargit_les_colonnes()
    {
        // Régression repérée à la revue visuelle : dans le défilement horizontal, la largeur disponible est illimitée ; l'avertissement « Ce montant est élevé… »,
        // qui doit passer à la ligne, s'étalait sur UNE ligne et gonflait toutes les colonnes (en-têtes décalés des cases, bord droit coupé).
        // Comme dans l'application : l'onglet est hébergé dans un ScrollViewer vertical, lui-même dans la page (sans cet hébergeur, le défaut ne se reproduit pas).
        var cadre = CadreFrais.AvecDonnees();
        // Le défaut n'apparaît que si la somme des colonnes gonflées dépasse la largeur disponible : il faut assez de types.
        foreach (var nom in new[] { "Cantine", "Transport", "Uniforme" })
        {
            cadre.Types.Ajouter(nom);
        }

        var vm = cadre.CreerConteneur();
        await vm.Tarifs.ChargerAsync();
        var vue = new ParametresFraisView { DataContext = vm };
        var fenetre = Realiser(new ScrollViewer { Content = new Border { Padding = new Thickness(24), Child = vue } }, 1366, 1300);
        try
        {
            double[] LargeursDesCases() => vue.GetVisualDescendants().OfType<CelluleTarifView>().Select(c => Math.Round(c.Bounds.Width, 1)).Distinct().ToArray();
            double LargeurDeLaMatrice() => vue.GetVisualDescendants().OfType<UniformGrid>().First().Bounds.Width;

            var avant = LargeursDesCases();
            var largeurAvant = LargeurDeLaMatrice();
            Assert.Single(avant);

            var cellule = Cellule(vm.Tarifs, "6ème", "Scolarité");
            cellule.CommencerCommand.Execute(null);
            cellule.Brouillon = "3 000 000";
            Remesurer(fenetre);

            Assert.NotNull(cellule.Avertissement);
            Assert.Equal(avant, LargeursDesCases());
            Assert.Equal(largeurAvant, LargeurDeLaMatrice());
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_bouton_Appliquer_a_tous_et_le_bouton_Copier_sont_relies_a_leurs_commandes()
    {
        var (_, vm, vue, fenetre) = await CreerAsync();
        try
        {
            var colonne = vm.Tarifs.Colonnes.Single(c => c.Nom == "Scolarité");
            var ligne = vm.Tarifs.Lignes.Single(l => l.NiveauNom == "6ème");

            Assert.True(BoutonDeCommande(vue, colonne.AppliquerATousCommand).IsEffectivelyVisible);
            Assert.True(BoutonDeCommande(vue, ligne.CopierCommand).IsEffectivelyVisible);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Choisir_une_pastille_de_periode_change_la_matrice()
    {
        var (_, vm, vue, fenetre) = await CreerAsync(preparer: c => c.Grilles.Ajouter(c.Scolarite, c.Trimestre1, c.Sixieme, 15000m));
        try
        {
            Assert.DoesNotContain(F(15000m), Textes(vue));

            var pastille = BoutonDeCommande(vue, vm.Tarifs.Periodes[1].SelectionnerCommand);
            Assert.True(pastille.Classes.Contains("pastille"));
            pastille.Command!.Execute(null);
            Remesurer(fenetre);

            Assert.Contains(F(15000m), Textes(vue));
            Assert.True(BoutonDeCommande(vue, vm.Tarifs.Periodes[1].SelectionnerCommand).Classes.Contains("selected"));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_selecteur_de_type_d_enseignement_n_apparait_que_si_les_deux_sont_actifs()
    {
        var (_, _, vueUn, fenetreUn) = await CreerAsync(preparer: c => c.TypesEnseignement.Preactiver(TypeEnseignementApi.General));
        try
        {
            Assert.DoesNotContain("Type d'enseignement", Textes(vueUn));
        }
        finally
        {
            fenetreUn.Close();
        }

        var (_, _, vueDeux, fenetreDeux) = await CreerAsync(preparer: c =>
        {
            c.TypesEnseignement.Preactiver(TypeEnseignementApi.General);
            c.TypesEnseignement.Preactiver(TypeEnseignementApi.Professionnel);
        });
        try
        {
            var textes = Textes(vueDeux);
            Assert.Contains("Type d'enseignement", textes);
            Assert.Contains("Général", textes);
            Assert.Contains("Professionnel", textes);
        }
        finally
        {
            fenetreDeux.Close();
        }
    }

    // ---------- États et bandeaux ----------

    [AvaloniaFact]
    public async Task Les_anciens_tarifs_s_affichent_avec_leur_motif_et_leurs_deux_actions()
    {
        var (_, vm, vue, fenetre) = await CreerAsync(preparer: c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 45000m));
        try
        {
            var textes = Textes(vue);

            Assert.Contains("1 ancien tarif à vérifier", textes);
            Assert.Contains("Sans niveau de classe", textes);
            Assert.Contains("Scolarité — Annuel", textes);
            var ancien = vm.Tarifs.AnciensTarifs.Single();
            Assert.True(BoutonDeCommande(vue, ancien.ConvertirCommand).IsEffectivelyVisible);
            Assert.True(BoutonDeCommande(vue, ancien.RetirerCommand).IsEffectivelyVisible);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Sans_niveau_l_ecran_explique_quoi_faire_au_lieu_d_une_zone_blanche()
    {
        var cadre = new CadreFrais();
        cadre.Types.Ajouter("Scolarité");
        cadre.Periodes.Ajouter("Annuel");
        var vm = cadre.CreerConteneur();
        await vm.Tarifs.ChargerAsync();
        var vue = new ParametresFraisView { DataContext = vm };
        var fenetre = Realiser(vue);
        try
        {
            var textes = Textes(vue);

            Assert.Contains("Aucun niveau de classe", textes);
            Assert.Contains(textes, t => t.Contains("Niveaux et filières"));
            Assert.DoesNotContain("Période", textes);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Le_bandeau_de_couverture_dit_combien_de_cases_n_ont_pas_de_tarif()
    {
        var (_, _, vue, fenetre) = await CreerAsync();
        try
        {
            Assert.Contains("8 cases sans tarif sur 8 pour « Annuel ». Cliquez sur « + » pour les définir.", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task Un_resultat_s_affiche_dans_un_bandeau_en_haut_de_la_section()
    {
        var (_, vm, vue, fenetre) = await CreerAsync();
        try
        {
            await Saisir(vm.Tarifs, "CP", "Scolarité", "45 000");
            Remesurer(fenetre);

            var textes = Textes(vue);
            Assert.Contains($"Tarif de CP enregistré : {F(45000m)} (« Scolarité », Annuel). Les élèves déjà inscrits dans ce niveau sont facturés si le frais est obligatoire.", textes);
        }
        finally
        {
            fenetre.Close();
        }
    }

    private static async Task Saisir(TarifsViewModel vm, string niveau, string type, string texte)
    {
        var cellule = Cellule(vm, niveau, type);
        cellule.CommencerCommand.Execute(null);
        cellule.Brouillon = texte;
        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)cellule.ValiderCommand).ExecuteAsync(null);
    }

    [AvaloniaFact]
    public async Task Sans_les_droits_les_cases_sont_desactivees_et_la_lecture_seule_est_expliquee()
    {
        var (_, vm, vue, fenetre) = await CreerAsync(preparer: c =>
        {
            // GrilleTarifaireConsulter (sans GrilleTarifaireModifier) : consultation permise,
            // modification refusée — c'est précisément ce que ce test vérifie. Sans
            // GrilleTarifaireConsulter (ni TypeFraisConsulter/PeriodeFraisConsulter), l'onglet
            // entier serait masqué par le garde-fou AccesRefuseMessage (2026-10-17, sous-projet 1
            // du masquage d'écrans sensibles) avant même d'atteindre cette grille.
            SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur", [CodesPermission.GrilleTarifaireConsulter]);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
        });
        try
        {
            var bouton = BoutonDeCommande(vue, Cellule(vm.Tarifs, "6ème", "Scolarité").CommencerCommand);
            Assert.False(bouton.IsEffectivelyEnabled);
            Assert.Contains("Lecture seule", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    // ---------- Types et périodes ----------

    [AvaloniaFact]
    public async Task La_liste_des_types_dit_l_origine_l_usage_et_le_champ_d_ajout_est_present()
    {
        var (_, vm, vue, fenetre) = await CreerAsync(preparer: c =>
        {
            var utilise = c.Types.Ajouter("Cantine");
            c.Dependants.UsagesTypes[utilise.Id] = new DependantsFrais(12, 340);
            c.Types.Ajouter("Transport", archive: true);
        });
        try
        {
            vm.SelectionnerSectionCommand.Execute("types");
            Remesurer(fenetre);

            var textes = Textes(vue);
            Assert.Contains("Cantine", textes);
            Assert.Contains("Propre à votre établissement · Payé à chaque période · 12 tarifs et 340 échéanciers", textes);
            Assert.Contains("Payé une seule fois par an", textes);
            Assert.Contains("Ajouter un type de frais", textes);
            Assert.Contains("Ajouter le type de frais", textes);
            Assert.Contains("Afficher les archivés (1)", textes);
            Assert.DoesNotContain("Transport", textes);

            vm.Types.BasculerArchivesCommand.Execute(null);
            Remesurer(fenetre);

            Assert.Contains("Transport", Textes(vue));
            Assert.Contains("Restaurer", Textes(vue));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task La_liste_des_periodes_et_son_champ_d_ajout_s_affichent()
    {
        var (_, vm, vue, fenetre) = await CreerAsync();
        try
        {
            vm.SelectionnerSectionCommand.Execute("periodes");
            Remesurer(fenetre);

            var textes = Textes(vue);
            Assert.Contains("Annuel", textes);
            Assert.Contains("Trimestre 1", textes);
            Assert.Contains("Ajouter la période", textes);
            Assert.Contains("Jamais utilisé", textes.Select(t => t.Split(" · ").Last()));
        }
        finally
        {
            fenetre.Close();
        }
    }

    // ---------- Écran étroit ----------

    [AvaloniaFact]
    public async Task Sur_ecran_etroit_la_matrice_devient_une_carte_par_niveau()
    {
        var (_, _, vue, fenetre) = await CreerAsync(largeur: 420, compact: true, preparer: c => c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m));
        try
        {
            var textes = Textes(vue);

            Assert.DoesNotContain("Appliquer à tous", textes);
            Assert.Contains("Copier depuis un autre niveau…", textes);
            Assert.Equal(4, textes.Count(t => t == "Copier depuis un autre niveau…"));
            Assert.Contains(F(45000m), textes);
            // En carte, chaque case porte le nom de son type (la colonne qui le portait n'existe plus).
            Assert.Equal(4, textes.Count(t => t == "Scolarité"));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1366, false)]
    [InlineData(900, false)]
    [InlineData(420, true)]
    public async Task Aucun_texte_ne_deborde_de_la_fenetre_ni_sur_grand_ecran_ni_sur_ecran_etroit(double largeur, bool compact)
    {
        var (_, vm, vue, fenetre) = await CreerAsync(largeur, compact, c =>
        {
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 45000m);
            c.Grilles.Ajouter(c.Scolarite, c.Annuel, null, 41000m);
        });
        try
        {
            foreach (var section in new[] { "tarifs", "types", "periodes" })
            {
                vm.SelectionnerSectionCommand.Execute(section);
                Remesurer(fenetre);

                // La matrice a son propre défilement horizontal : on ne contrôle ici que les textes HORS de ce défilement.
                foreach (var texte in vue.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !EstDansDefilementHorizontal(t)))
                {
                    var droite = texte.TranslatePoint(new Point(texte.Bounds.Width, 0), fenetre);
                    Assert.True(droite is { } p && p.X <= largeur + 0.5, $"Le texte « {Contenu(texte)} » ({section}, {largeur} px) dépasse à droite de la fenêtre : {droite?.X:F0} px.");
                }
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    private static bool EstDansDefilementHorizontal(Visual visuel) =>
        visuel.GetVisualAncestors().OfType<ScrollViewer>().Any(s => s.HorizontalScrollBarVisibility == ScrollBarVisibility.Auto);

    // ---------- Captures (Finances, Travail 2d) : FRAIS_CAPTURES=<dossier> pour les produire ----------

    [AvaloniaFact]
    public async Task Captures_sur_trois_largeurs()
    {
        var dossier = Environment.GetEnvironmentVariable("FRAIS_CAPTURES");
        if (dossier is null) return;
        System.IO.Directory.CreateDirectory(dossier);
        void Enregistrer(Window fenetre, string nom)
        {
            Remesurer(fenetre);
            Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(fenetre)!.Save(System.IO.Path.Combine(dossier, nom), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            fenetre.Close();
        }

        foreach (var (largeur, compact) in new[] { (1500d, false), (1000d, false), (420d, true) })
        {
            foreach (var section in new[] { "tarifs", "types" })
            {
                var (_, vm, _, fenetre) = await CreerAsync(largeur, compact, c =>
                {
                    c.Grilles.Ajouter(c.Scolarite, c.Annuel, c.Sixieme, 75000m);
                    c.Types.Ajouter("Cantine", obligatoire: false);
                });
                vm.SectionCle = section;
                Enregistrer(fenetre, $"frais-{section}-{largeur}.png");
            }
        }

        var faux = new FauxReglagesCapture();
        foreach (var largeur in new[] { 700d, 420d })
        {
            var modale = new GenieSoft.Client.ViewModels.Modals.ReglagesTypeFraisViewModel(faux, Guid.NewGuid(), "Scolarité", modifiable: true);
            await modale.ChargerAsync();
            Enregistrer(Realiser(new GenieSoft.Client.Views.Modals.ReglagesTypeFraisView { DataContext = modale }, largeur, 900), $"frais-reglages-{largeur}.png");
        }
    }

    private sealed class FauxReglagesCapture : IServiceReglagesTypeFrais
    {
        public Task<ReglagesTypeFrais?> ChargerAsync(Guid typeFraisId, System.Threading.CancellationToken ct) =>
            Task.FromResult<ReglagesTypeFrais?>(new ReglagesTypeFrais("2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 31),
                [new(Guid.NewGuid(), "6e A", "6e", false), new(Guid.NewGuid(), "6e B", "6e", true), new(Guid.NewGuid(), "5e A", "5e", false), new(Guid.NewGuid(), "5e B", "5e", false)],
                [new(Guid.NewGuid(), "1er trimestre", new DateTime(2026, 10, 15)), new(Guid.NewGuid(), "2e trimestre", new DateTime(2027, 1, 15)), new(Guid.NewGuid(), "3e trimestre", null)]));

        public Task<int> DefinirExclusionAsync(Guid typeFraisId, Guid classeId, bool exclue, System.Threading.CancellationToken ct) => Task.FromResult(0);

        public Task DefinirEcheanceAsync(Guid typeFraisId, Guid periodeId, DateTime dateLimite, System.Threading.CancellationToken ct) => Task.CompletedTask;
    }
}
