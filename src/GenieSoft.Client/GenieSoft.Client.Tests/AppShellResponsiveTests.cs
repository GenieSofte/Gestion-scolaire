using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le repli automatique de la sidebar sous AppShell.SeuilRepliLargeur
/// (1024px, repris du breakpoint déjà défini dans
/// PLAN/prototype/design-system.css §15 "Responsive" mais jamais implémenté
/// côté Avalonia avant cette revue — voir le commentaire de tête d'AppShell.cs)
/// — chantier "responsive fenêtre desktop" discuté avec l'utilisateur.
/// Collection séquentielle : même raison que AppShellBadgeUtilisateurTests
/// (fenetre.Close() obligatoire dans chaque test).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellResponsiveTests
{
    private static (AppShell Shell, Window Fenetre) CreerShell(double largeur, double hauteur = 900)
    {
        var shell = new AppShell { Content = new TextBlock { Text = "Contenu de démonstration" } };
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = shell };
        fenetre.Show();
        fenetre.Measure(new Avalonia.Size(largeur, hauteur));
        fenetre.Arrange(new Avalonia.Rect(0, 0, largeur, hauteur));
        return (shell, fenetre);
    }

    /// <summary>Largeur RÉELLEMENT rendue de la colonne sidebar (Grid racine
    /// du ControlTemplate, colonne 0) — pas seulement la propriété C#
    /// <see cref="AppShell.SidebarLargeur"/>. Les deux ont divergé une
    /// première fois en pratique : un {TemplateBinding} posé sur
    /// ColumnDefinition.Width échouait silencieusement (ColumnDefinition
    /// n'a pas de TemplatedParent), la colonne retombant sur le défaut de
    /// GridLength (1*, identique à la colonne de contenu) — un partage
    /// 50/50 jamais détecté par un test qui ne lisait que SidebarLargeur,
    /// trouvé seulement par capture d'écran headless réelle. Corrigé avec
    /// un {Binding ..., RelativeSource={RelativeSource TemplatedParent}}
    /// explicite — ce test lit directement le rendu pour qu'une régression
    /// similaire ne puisse plus passer inaperçue.</summary>
    private static double LargeurSidebarRendue(AppShell shell)
        => shell.GetVisualDescendants().OfType<Grid>().First().ColumnDefinitions[0].ActualWidth;

    [AvaloniaFact]
    public void SidebarResteEtendueAuDessusDuSeuil()
    {
        var (shell, fenetre) = CreerShell(1200);
        try
        {
            Assert.False(shell.EstReplie);
            Assert.Equal(new GridLength(248), shell.SidebarLargeur);
            Assert.Equal(248, LargeurSidebarRendue(shell));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void SidebarSeRepliePileAuSeuil()
    {
        var (shell, fenetre) = CreerShell(AppShell.SeuilRepliLargeur);
        try
        {
            Assert.True(shell.EstReplie);
            Assert.Equal(new GridLength(72), shell.SidebarLargeur);
            Assert.Equal(72, LargeurSidebarRendue(shell));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void SidebarSeRepliesousLeSeuil()
    {
        var (shell, fenetre) = CreerShell(900);
        try
        {
            Assert.True(shell.EstReplie);
            Assert.Equal(new GridLength(72), shell.SidebarLargeur);
            Assert.Equal(72, LargeurSidebarRendue(shell));
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void SidebarReprendSaLargeurQuandLaFenetreSAgranditDeNouveau()
    {
        var (shell, fenetre) = CreerShell(900);
        try
        {
            Assert.True(shell.EstReplie);

            // Simule le réagrandissement directement sur AppShell (plutôt que
            // de rejouer un cycle complet Measure/Arrange depuis la Window,
            // peu fiable en mode headless pour un simple changement de
            // Width) : c'est la Bounds d'AppShell elle-même qui pilote
            // EstReplie (voir AppShell.OnPropertyChanged), pas celle de son
            // conteneur.
            shell.Measure(new Avalonia.Size(1200, 900));
            shell.Arrange(new Avalonia.Rect(0, 0, 1200, 900));

            Assert.False(shell.EstReplie);
            Assert.Equal(new GridLength(248), shell.SidebarLargeur);

            // Pas de vérification LargeurSidebarRendue ici : la propagation
            // du changement de ColumnDefinition.Width jusqu'à l'ActualWidth
            // rendu passe par la file du Dispatcher, que deux appels manuels
            // Measure/Arrange successifs ne suffisent pas à vider en mode
            // headless (vérifié : reste bloqué sur l'ancienne valeur même
            // après un second passage). La correspondance SidebarLargeur ->
            // rendu réel est déjà couverte, à la construction, par les 3
            // tests précédents — celui-ci vérifie seulement que les
            // propriétés C# réagissent bien au changement de Bounds.
        }
        finally
        {
            fenetre.Close();
        }
    }
}
