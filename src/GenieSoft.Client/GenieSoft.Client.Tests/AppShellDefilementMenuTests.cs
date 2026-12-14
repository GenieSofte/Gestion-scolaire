using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Le menu latéral garde sa position d'un écran à l'autre (l'AppShell est reconstruit à chaque navigation) et montre l'onglet
/// actif s'il est caché. Fenêtre basse (500 px) : le menu défile.</summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellDefilementMenuTests
{
    private static (AppShell Shell, Window Fenetre, ScrollViewer Menu) Ouvrir(string navActif)
    {
        var shell = new AppShell { NavActif = navActif, Content = new TextBlock { Text = "Écran" } };
        var fenetre = new Window { Width = 1280, Height = 500, Content = shell };
        fenetre.Show();
        Dispatcher.UIThread.RunJobs();
        var menu = shell.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Name == "PART_DefilementMenu");
        return (shell, fenetre, menu);
    }

    [AvaloniaFact]
    public void Le_menu_reste_en_bas_apres_un_clic_sur_un_onglet_du_bas()
    {
        AppShell.DefilementMenu = 0;
        var (_, f1, menu1) = Ouvrir("tableau-de-bord");
        var bas = menu1.Extent.Height - menu1.Viewport.Height;
        Assert.True(bas > 0, "la fenêtre de test doit faire défiler le menu");
        menu1.Offset = new Avalonia.Vector(0, bas);
        Dispatcher.UIThread.RunJobs();
        f1.Close();

        var (_, f2, menu2) = Ouvrir("parametres");
        try
        {
            Assert.Equal(bas, menu2.Offset.Y, 1);
        }
        finally
        {
            f2.Close();
            AppShell.DefilementMenu = 0;
        }
    }

    /// <summary>Captures de contrôle (méthode du projet) si CAPTURES_MENU est posée : Paramètres ouvert, menu en bas, à 4 largeurs.</summary>
    [AvaloniaFact]
    public void Captures_du_menu_garde_en_bas()
    {
        if (System.Environment.GetEnvironmentVariable("CAPTURES_MENU") is not { Length: > 0 } dossier) return;
        System.IO.Directory.CreateDirectory(dossier);
        foreach (var largeur in new[] { 1500, 1280, 1100, 900 })
        {
            AppShell.DefilementMenu = 10_000; // ramené au bas réel par le défilement
            var shell = new AppShell { NavActif = "parametres", Content = new TextBlock { Text = "Paramètres" } };
            var fenetre = new Window { Width = largeur, Height = 600, Content = shell };
            fenetre.Show();
            Dispatcher.UIThread.RunJobs();
            fenetre.CaptureRenderedFrame()!.Save(System.IO.Path.Combine(dossier, $"menu-{largeur}.png"));
            fenetre.Close();
        }
        AppShell.DefilementMenu = 0;
    }

    [AvaloniaFact]
    public void Un_onglet_actif_cache_defile_juste_assez_pour_se_montrer()
    {
        AppShell.DefilementMenu = 0;
        var (_, f, menu) = Ouvrir("parametres"); // ouvert par Ctrl+K : le menu était en haut
        try
        {
            Assert.True(menu.Offset.Y > 0);
            var actif = menu.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("actif"));
            var haut = actif.TranslatePoint(new Avalonia.Point(0, 0), menu)!.Value.Y;
            Assert.InRange(haut, 0, menu.Viewport.Height - actif.Bounds.Height);
        }
        finally
        {
            f.Close();
            AppShell.DefilementMenu = 0;
        }
    }
}
