using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Modals;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Modals;

/// <summary>Rendu réel de la fenêtre du guide d'utilisation (2026-10-28) : sommaire et bouton Fermer à l'écran, texte du chapitre choisi
/// affiché. Les captures vont dans CAPTURES_GUIDE si la variable est posée.</summary>
[Collection("État applicatif statique séquentiel")]
public class GuideUtilisationRenduTests
{
    private static void Enregistrer(WriteableBitmap image, string nom)
    {
        var dossier = Environment.GetEnvironmentVariable("CAPTURES_GUIDE");
        if (string.IsNullOrEmpty(dossier)) return;
        Directory.CreateDirectory(dossier);
        image.Save(Path.Combine(dossier, nom), PngBitmapEncoderOptions.Default);
    }

    [AvaloniaTheory]
    [InlineData(1280, 800, "ordinateur")]
    [InlineData(1024, 640, "petit-ecran")]
    public void Le_sommaire_le_chapitre_et_le_bouton_fermer_restent_a_l_ecran(double largeur, double hauteur, string format)
    {
        var vm = new GuideUtilisationViewModel();
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = new GuideUtilisationView { DataContext = vm } };
        fenetre.Show();
        try
        {
            vm.ChapitreSelectionne = vm.Chapitres[3];
            var image = fenetre.CaptureRenderedFrame();
            Assert.NotNull(image);
            Enregistrer(image!, $"guide-{format}.png");

            var fermer = fenetre.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Fermer");
            var coin = fermer.TranslatePoint(new Point(fermer.Bounds.Width, fermer.Bounds.Height), fenetre)!.Value;
            Assert.True(coin.X <= largeur + 0.5 && coin.Y <= hauteur + 0.5, $"« Fermer » sort de la fenêtre ({coin.X:0}×{coin.Y:0}).");

            var textes = fenetre.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? t.Inlines?.Text).ToList();
            Assert.Contains("3. Secrétariat : élèves et documents", textes);
            Assert.Contains("Enregistrer un nouvel élève", textes);
            Assert.Equal(vm.Chapitres.Count, fenetre.GetVisualDescendants().OfType<ListBoxItem>().Count());
        }
        finally
        {
            fenetre.Close();
        }
    }
}
