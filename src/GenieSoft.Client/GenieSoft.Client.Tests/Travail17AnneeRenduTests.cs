using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 17a : le bloc « Année » tient dans l'en-tête de la barre (il débordait sous le filet), à 3 largeurs.
/// Les captures vont dans CAPTURES_ANNEE si la variable est posée.</summary>
[Collection("État applicatif statique séquentiel")]
public class Travail17AnneeRenduTests
{
    [AvaloniaTheory]
    [InlineData(1440, "large")]
    [InlineData(1100, "moyen")]
    [InlineData(800, "etroit")]
    public void Le_bloc_annee_reste_dans_l_en_tete(double largeur, string nom)
    {
        AnneeActive.Definir(
        [
            new(Guid.NewGuid(), "2025-2026", new(2025, 9, 1), new(2026, 7, 31), "Cloturee"),
            new(Guid.NewGuid(), "2026-2027", new(2026, 9, 1), new(2027, 7, 31), "EnCours"),
        ], new DateTime(2026, 12, 4));
        var shell = new AppShell { Content = new TextBlock { Text = "Contenu" } };
        var fenetre = new Window { Width = largeur, Height = 800, Content = shell };
        try
        {
            fenetre.Show();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var image = fenetre.CaptureRenderedFrame();
            Assert.NotNull(image);

            var bouton = shell.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("sidebar-annee") && b.IsEffectivelyVisible);
            if (bouton is not null) // barre dépliée : le bloc complet
            {
                var entete = bouton.GetVisualAncestors().OfType<Border>().First(b => b.MinHeight == 64);
                var bas = bouton.TranslatePoint(new Point(0, bouton.Bounds.Height), entete)!.Value.Y;
                Assert.True(bas <= entete.Bounds.Height, $"Le bloc Année dépasse de l'en-tête ({bas:0} > {entete.Bounds.Height:0}).");
            }
            else // barre repliée : l'année courte reste visible
            {
                Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "26-27" && t.IsEffectivelyVisible);
            }

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_ANNEE");
            if (!string.IsNullOrEmpty(dossier))
            {
                Directory.CreateDirectory(dossier);
                image!.Save(Path.Combine(dossier, $"annee-{nom}-{largeur:0}.png"));
            }
        }
        finally
        {
            fenetre.Close();
            AnneeActive.Definir([], new DateTime(2026, 12, 4));
        }
    }
}
