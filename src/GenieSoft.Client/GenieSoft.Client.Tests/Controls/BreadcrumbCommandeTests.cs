using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests.Controls;

/// <summary>Le clic sur un maillon non courant exécute la commande du fil d'Ariane ; le maillon courant ne fait rien.</summary>
public class BreadcrumbCommandeTests
{
    [AvaloniaFact]
    public void Clic_sur_un_maillon_execute_la_commande_avec_ce_maillon()
    {
        BreadcrumbItem? recu = null;
        var fil = new Breadcrumb
        {
            Items = [new("Élèves", false), new("Carte scolaire", true)],
            Commande = new RelayCommand<BreadcrumbItem>(m => recu = m),
        };
        var fenetre = new Window { Width = 600, Height = 200, Content = fil };
        fenetre.Show();
        try
        {
            fenetre.UpdateLayout();
            var maillons = fil.GetVisualDescendants().OfType<TextBlock>().ToList();

            Cliquer(fenetre, maillons.Single(t => t.Text == "Carte scolaire"));
            Assert.Null(recu);

            Cliquer(fenetre, maillons.Single(t => t.Text == "Élèves"));
            Assert.Equal("Élèves", recu?.Texte);
        }
        finally
        {
            fenetre.Close();
        }
    }

    private static void Cliquer(Window fenetre, Control cible)
    {
        var centre = cible.TranslatePoint(new Point(cible.Bounds.Width / 2, cible.Bounds.Height / 2), fenetre)!.Value;
        fenetre.MouseDown(centre, MouseButton.Left);
        fenetre.MouseUp(centre, MouseButton.Left);
    }
}
