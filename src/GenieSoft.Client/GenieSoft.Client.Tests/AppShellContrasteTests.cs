using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Garde-fou de lisibilité et de positionnement de la marque dans la sidebar
/// (RAPPORT.md §112). Les ratios annoncés en commentaire dans Theme.Light/Dark.axaml
/// sont calculés « sur Paper » : ils ne valent pas ici, la sidebar ayant un fond fixe
/// (#1E4636) dans les deux thèmes et ses propres encres. Ce test lit les couleurs
/// RÉELLEMENT rendues (pas le fichier XAML) et échoue si un texte passe sous le seuil.
/// Collection séquentielle : fenetre.Close() obligatoire dans chaque test, comme
/// AppShellResponsiveTests.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellContrasteTests
{
    private static Color FondSidebar => Color.Parse(GenieSoft.Client.Services.PaletteBarreLaterale.Trouver(GenieSoft.Client.Services.PaletteBarreLaterale.Selectionnee).Fond);

    /// <summary>Écart toléré entre le centre de la marque et celui des icônes de
    /// navigation, en pixels (arrondis de mise en page et barre active de 3 px incluses).</summary>
    private const double ToleranceAlignement = 2.0;

    private static IReadOnlyList<NavGroupe> Navigation() =>
    [
        new NavGroupe(null, [new NavElement("tableau-de-bord", "Tableau de bord", "IconDashboard")]),
        new NavGroupe("SCOLARITÉ",
        [
            new NavElement("eleves", "Élèves", "IconUsers"),
            new NavElement("classes", "Classes", "IconBook"),
        ]),
        new NavGroupe("ADMINISTRATION", [new NavElement("finances", "Finances", "IconWallet", "3")]),
    ];

    private static (AppShell Shell, Window Fenetre) Creer(double largeur, bool sombre)
    {
        var shell = new AppShell
        {
            Content = new TextBlock { Text = "Contenu de démonstration" },
            NavGroups = Navigation(),
            NavActif = "eleves",
        };
        var fenetre = new Window
        {
            Width = largeur,
            Height = 768,
            Content = shell,
            RequestedThemeVariant = sombre ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        fenetre.Show();
        Dispatcher.UIThread.RunJobs();
        fenetre.Measure(new Size(largeur, 768));
        fenetre.Arrange(new Rect(0, 0, largeur, 768));
        Dispatcher.UIThread.RunJobs();
        return (shell, fenetre);
    }

    private static Border Panneau(AppShell shell) =>
        shell.GetVisualDescendants().OfType<Border>()
            .First(b => b.Background is ISolidColorBrush s && s.Color == FondSidebar);

    private static Color Couleur(IBrush? pinceau)
    {
        Assert.IsAssignableFrom<ISolidColorBrush>(pinceau);
        return ((ISolidColorBrush)pinceau!).Color;
    }

    private static MarqueGenieSchool Marque(AppShell shell) =>
        shell.GetVisualDescendants().OfType<MarqueGenieSchool>().First(m => m.IsEffectivelyVisible);

    private static double CentreX(Control c, Visual racine) =>
        c.TranslatePoint(new Point(c.Bounds.Width / 2, 0), racine)!.Value.X;

    private static IEnumerable<TextBlock> Textes(AppShell shell) =>
        shell.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible);

    [Fact]
    public void LeCalculDeContrasteSuitLaDefinitionWcag()
    {
        Assert.Equal(21.0, ContrasteWcag.Ratio(Colors.Black, Colors.White), 2);
        Assert.Equal(1.0, ContrasteWcag.Ratio(Colors.White, Colors.White), 2);
        // Valeurs vérifiées à la main : blanc cassé sur le vert de la sidebar.
        Assert.Equal(10.14, ContrasteWcag.Ratio(Color.Parse("#FBFAF7"), Color.Parse("#1E4636")), 2);
        // Ordre indifférent.
        Assert.Equal(ContrasteWcag.Ratio(Colors.Black, Colors.White), ContrasteWcag.Ratio(Colors.White, Colors.Black), 6);
    }

    [Fact]
    public void UneCouleurTranslucideEstComposeeSurSonFond()
    {
        var blancCasse80 = Color.FromArgb(0xCC, 0xFB, 0xFA, 0xF7);
        var vue = ContrasteWcag.Compose(blancCasse80, Color.Parse("#1E4636"));
        Assert.Equal(Color.Parse("#CFD6D0"), vue);
        Assert.True(ContrasteWcag.Ratio(vue, Color.Parse("#1E4636")) >= ContrasteWcag.SeuilTresLisible);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LesEncresDeLaSidebarSontLisiblesSurSonFond(bool sombre)
    {
        var (shell, fenetre) = Creer(1366, sombre);
        try
        {
            var panneau = Panneau(shell);
            var variante = sombre ? ThemeVariant.Dark : ThemeVariant.Light;
            var attendus = new (string Cle, double Minimum)[]
            {
                ("InkBrush", ContrasteWcag.SeuilTresLisible),
                ("InkMutedBrush", ContrasteWcag.SeuilTresLisible),
                ("InkFaintBrush", ContrasteWcag.SeuilTexte),
            };

            foreach (var (cle, minimum) in attendus)
            {
                Assert.True(panneau.TryFindResource(cle, variante, out var valeur), $"{cle} introuvable dans la sidebar.");
                var ratio = ContrasteWcag.Ratio(Couleur(valeur as IBrush), FondSidebar);
                Assert.True(ratio >= minimum, $"{cle} : {ratio:F2}:1 sur le fond de la sidebar, {minimum}:1 attendu.");
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LeNomDeMarqueEstTresLisible(bool sombre)
    {
        var (shell, fenetre) = Creer(1366, sombre);
        try
        {
            var nom = Textes(shell).Single(t => t.Text == "GénieSchool");
            var ratio = ContrasteWcag.Ratio(Couleur(nom.Foreground), FondSidebar);
            Assert.True(ratio >= ContrasteWcag.SeuilTresLisible, $"Nom de marque : {ratio:F2}:1.");
            Assert.True(nom.FontSize >= 18, $"Nom de marque en {nom.FontSize} px : 18 px attendus.");
        }
        finally
        {
            fenetre.Close();
        }
    }

    /// <summary>Fond réellement derrière un texte : premier aplat opaque (ou translucide, composé)
    /// rencontré en remontant jusqu'au panneau de la sidebar.</summary>
    private static Color FondEffectif(Visual element, Border panneau)
    {
        for (var v = element.GetVisualParent(); v is not null; v = v.GetVisualParent())
        {
            IBrush? pinceau = v switch
            {
                Border b => b.Background,
                Panel p => p.Background,
                TemplatedControl t => t.Background,
                _ => null,
            };
            if (pinceau is ISolidColorBrush s && s.Color.A > 0)
                return s.Color.A == 255 ? s.Color : ContrasteWcag.Compose(s.Color, FondEffectif(v, panneau));
            if (ReferenceEquals(v, panneau)) break;
        }

        return FondSidebar;
    }

    /// <summary>Le défaut d'origine : les TextBlock sans Foreground explicite héritaient de l'encre du
    /// THÈME (#12211B en thème clair) au lieu de celle de la sidebar, d'où un nom de marque quasi
    /// invisible sur le fond vert. Ce test balaie TOUS les textes visibles du panneau.</summary>
    [AvaloniaTheory]
    [InlineData(false, 1366)]
    [InlineData(true, 1366)]
    [InlineData(false, 900)]
    [InlineData(true, 900)]
    public void TousLesTextesDeLaSidebarSontLisiblesSurLeurFondReel(bool sombre, int largeur)
    {
        var (shell, fenetre) = Creer(largeur, sombre);
        try
        {
            var panneau = Panneau(shell);
            var echecs = new List<string>();
            var examines = 0;

            foreach (var texte in panneau.GetVisualDescendants().OfType<TextBlock>()
                         .Where(t => t.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(t.Text)))
            {
                examines++;
                var fond = FondEffectif(texte, panneau);
                var encre = texte.Foreground is ISolidColorBrush s ? ContrasteWcag.Compose(s.Color, fond) : (Color?)null;
                if (encre is null)
                {
                    echecs.Add($"« {texte.Text} » : couleur non résolue");
                    continue;
                }

                var ratio = ContrasteWcag.Ratio(encre.Value, fond);
                if (ratio < ContrasteWcag.SeuilTexte)
                    echecs.Add($"« {texte.Text} » {encre} sur {fond} : {ratio:F2}:1");
            }

            // Barre repliée : un texte de moins qu'avant, le « G » n'existe plus (le logo est une image).
            Assert.True(examines >= 2, $"Seulement {examines} texte(s) examiné(s) : le balayage ne voit rien.");
            Assert.True(echecs.Count == 0, "Textes sous 4,5:1 : " + string.Join(" ; ", echecs));
        }
        finally
        {
            fenetre.Close();
        }
    }

    /// <summary>Même défaut que le texte, pour les pictogrammes : l'icône d'état de synchronisation
    /// utilisait Sage600Brush (couleur du THÈME, #2D6A4F en clair) sur le fond vert fixe : invisible.
    /// Seuil des éléments graphiques : 3:1.</summary>
    [AvaloniaTheory]
    [InlineData(false, 1366)]
    [InlineData(true, 1366)]
    [InlineData(false, 900)]
    [InlineData(true, 900)]
    public void TousLesPictogrammesDeLaSidebarSeDetachentDeLeurFond(bool sombre, int largeur)
    {
        var (shell, fenetre) = Creer(largeur, sombre);
        try
        {
            var panneau = Panneau(shell);
            var echecs = new List<string>();
            var examines = 0;

            foreach (var icone in panneau.GetVisualDescendants().OfType<Icon>().Where(i => i.IsEffectivelyVisible))
            {
                examines++;
                var fond = FondEffectif(icone, panneau);
                if (icone.Foreground is not ISolidColorBrush s)
                {
                    echecs.Add("pictogramme sans couleur résolue");
                    continue;
                }

                var encre = ContrasteWcag.Compose(s.Color, fond);
                var ratio = ContrasteWcag.Ratio(encre, fond);
                if (ratio < ContrasteWcag.SeuilForme)
                    echecs.Add($"pictogramme {encre} sur {fond} : {ratio:F2}:1");
            }

            Assert.True(examines >= 4, $"Seulement {examines} pictogramme(s) examiné(s) : le balayage ne voit rien.");
            Assert.True(echecs.Count == 0, "Pictogrammes sous 3:1 : " + string.Join(" ; ", echecs));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void ReplieLeBoutonDeRechercheNAffichePlusDeFragmentDeTexte()
    {
        var (shell, fenetre) = Creer(900, sombre: false);
        try
        {
            Assert.True(shell.EstReplie);
            var bouton = shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("sidebar-search"));
            var visibles = bouton.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Empty(visibles);
        }
        finally
        {
            fenetre.Close();
        }
    }

    /// <summary>Le logo d'origine est vert foncé : posé sur le vert de la sidebar (identique dans les deux thèmes), il disparaîtrait
    /// (voir MarqueGenieSchoolTests pour la mesure sur les pixels). La sidebar doit donc imposer la variante inversée, jamais « Auto ».</summary>
    [AvaloniaTheory]
    [InlineData(false, 1366)]
    [InlineData(true, 1366)]
    [InlineData(false, 900)]
    [InlineData(true, 900)]
    public void LaMarqueDeLaSidebarEstInverseeDansLesDeuxThemes(bool sombre, int largeur)
    {
        var (shell, fenetre) = Creer(largeur, sombre);
        try
        {
            var marque = Marque(shell);

            Assert.Equal(VarianteMarque.Inversee, marque.Variante);
            Assert.Equal(VarianteMarque.Inversee, marque.VarianteEffective);
            Assert.NotNull(marque.Source);
            Assert.True(marque.Bounds.Width >= 32, $"Marque de {marque.Bounds.Width:F0} px : 32 px au moins attendus.");
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void LesTitresDeGroupeDeNavigationSontLisibles(bool sombre)
    {
        var (shell, fenetre) = Creer(1366, sombre);
        try
        {
            var titres = Textes(shell).Where(t => t.Text is "SCOLARITÉ" or "ADMINISTRATION").ToList();
            Assert.Equal(2, titres.Count);
            foreach (var titre in titres)
            {
                var ratio = ContrasteWcag.Ratio(Couleur(titre.Foreground), FondSidebar);
                Assert.True(ratio >= ContrasteWcag.SeuilTexte, $"Titre « {titre.Text} » : {ratio:F2}:1 (il faisait 3,00:1).");
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1366)]
    [InlineData(900)]
    public void LaMarqueEstCentreeSurLaColonneDesIcones(int largeur)
    {
        var (shell, fenetre) = Creer(largeur, sombre: false);
        try
        {
            var marque = Marque(shell);
            var bouton = shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("nav-item"));
            var icone = bouton.GetVisualDescendants().OfType<Icon>().First(i => i.IsEffectivelyVisible);

            var ecart = System.Math.Abs(CentreX(marque, shell) - CentreX(icone, shell));
            Assert.True(ecart <= ToleranceAlignement,
                $"Marque (centre {CentreX(marque, shell):F1}) et icônes (centre {CentreX(icone, shell):F1}) décalées de {ecart:F1} px.");
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void ReplieLIconeDeNavigationEstCentreeDansSaPastille()
    {
        var (shell, fenetre) = Creer(900, sombre: false);
        try
        {
            Assert.True(shell.EstReplie);
            var bouton = shell.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("nav-item"));
            var icone = bouton.GetVisualDescendants().OfType<Icon>().First(i => i.IsEffectivelyVisible);

            var ecart = System.Math.Abs(CentreX(icone, shell) - CentreX(bouton, shell));
            Assert.True(ecart <= ToleranceAlignement,
                $"Icône (centre {CentreX(icone, shell):F1}) décalée de {ecart:F1} px dans sa pastille (centre {CentreX(bouton, shell):F1}).");
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void LaSidebarAfficheLeNomGenieSchoolEtPlusLAncien()
    {
        var (shell, fenetre) = Creer(1366, sombre: false);
        try
        {
            var textes = Textes(shell).Select(t => t.Text).ToList();
            Assert.Contains("GénieSchool", textes);
            Assert.DoesNotContain(textes, t => t is not null && t.Contains("GénieSoft"));
        }
        finally
        {
            fenetre.Close();
        }
    }
}
