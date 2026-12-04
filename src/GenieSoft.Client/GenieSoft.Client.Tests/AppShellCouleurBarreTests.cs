using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 11a : choisir une couleur de barre latérale change VRAIMENT la barre affichée (fond et textes).</summary>
[Collection("État applicatif statique séquentiel")]
public class AppShellCouleurBarreTests
{
    private static Border Barre(AppShell shell) =>
        shell.GetVisualDescendants().OfType<Border>().First(b => b.Background is ISolidColorBrush && b.GetValue(TextElement.ForegroundProperty) is not null && b.Resources.ContainsKey("SageTintBrush"));

    [AvaloniaFact]
    public void Chaque_couleur_choisie_se_voit_sur_la_barre()
    {
        PaletteBarreLaterale.AppliquerEnregistree(); // comme App au démarrage
        var shell = new AppShell { Content = new TextBlock { Text = "x" }, NavGroups = [new NavGroupe(null, [new NavElement("eleves", "Élèves", "IconUsers")])], NavActif = "eleves" };
        var fenetre = new Window { Width = 1280, Height = 768, Content = shell };
        fenetre.Show();
        try
        {
            foreach (var p in PaletteBarreLaterale.Toutes)
            {
                Assert.True(PaletteBarreLaterale.Definir(p.Cle));
                Dispatcher.UIThread.RunJobs();
                var barre = Barre(shell);
                Assert.Equal(Color.Parse(p.Fond), ((ISolidColorBrush)barre.Background!).Color);
                Assert.Equal(Color.Parse(p.Encre), ((ISolidColorBrush)barre.GetValue(TextElement.ForegroundProperty)!).Color);
            }
        }
        finally
        {
            PaletteBarreLaterale.Definir(PaletteBarreLaterale.ParDefaut);
            fenetre.Close();
        }
    }
}
