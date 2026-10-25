using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Auth;
using GenieSoft.Client.Views.Modals;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>Rendu réel de l'écran d'acceptation : le texte défile dans sa carte, la case et les deux boutons restent à l'écran,
/// sur un grand écran comme sur un téléphone. Les captures vont dans CAPTURES_CONDITIONS si la variable est posée.</summary>
[Collection("État applicatif statique séquentiel")]
public class ConditionsUtilisationRenduTests : IDisposable
{
    public ConditionsUtilisationRenduTests()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Aïcha Moussa", []);
    }

    public void Dispose() => SessionUtilisateur.Fermer();

    private static void Enregistrer(WriteableBitmap image, string nom)
    {
        var dossier = Environment.GetEnvironmentVariable("CAPTURES_CONDITIONS");
        if (string.IsNullOrEmpty(dossier)) return;
        Directory.CreateDirectory(dossier);
        image.Save(Path.Combine(dossier, nom), PngBitmapEncoderOptions.Default);
    }

    private static void BoutonVisible(Window fenetre, string libelle)
    {
        var bouton = fenetre.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == libelle);
        var coin = bouton.TranslatePoint(new Point(bouton.Bounds.Width, bouton.Bounds.Height), fenetre)!.Value;
        Assert.True(bouton.IsEffectivelyVisible, $"« {libelle} » est masqué.");
        Assert.True(coin.X <= fenetre.Width + 0.5 && coin.Y <= fenetre.Height + 0.5,
            $"« {libelle} » sort de la fenêtre ({coin.X:0}×{coin.Y:0} pour {fenetre.Width:0}×{fenetre.Height:0}).");
    }

    [AvaloniaTheory]
    [InlineData(1280, 800, "conditions-ordinateur.png")]
    [InlineData(390, 780, "conditions-telephone.png")]
    public void La_zone_d_acceptation_reste_visible_et_le_texte_defile(double largeur, double hauteur, string capture)
    {
        var vue = new ConditionsUtilisationView();
        ((ConditionsUtilisationViewModel)vue.DataContext!).ConditionsLuesEtAcceptees = true;
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = vue };
        fenetre.Show();

        var image = fenetre.CaptureRenderedFrame();

        Assert.NotNull(image);
        BoutonVisible(fenetre, "Accepter et continuer");
        BoutonVisible(fenetre, "Refuser et se déconnecter");
        var defilement = vue.FindControl<ScrollViewer>("DefilementTexte")!;
        Assert.True(defilement.Extent.Height > defilement.Viewport.Height, "Le texte des conditions devrait défiler dans sa carte.");
        Assert.True(CaptureHeadless.NombreDeCouleurs(image!) > 50, "L'écran n'a pas été rendu.");
        Enregistrer(image!, capture);
    }

    [AvaloniaFact]
    public void La_politique_de_confidentialite_se_lit_dans_une_fenetre_qui_garde_son_bouton_fermer()
    {
        var vue = new DocumentLegalView { DataContext = DocumentLegalViewModel.PolitiqueConfidentialite() };
        var fenetre = new Window { Width = 900, Height = 760, Content = vue };
        fenetre.Show();

        var image = fenetre.CaptureRenderedFrame();

        Assert.NotNull(image);
        BoutonVisible(fenetre, "Fermer");
        Assert.True(CaptureHeadless.NombreDeCouleurs(image!) > 50, "La fenêtre n'a pas été rendue.");
        Enregistrer(image!, "politique-confidentialite.png");
    }

    [AvaloniaTheory]
    [InlineData(typeof(CheckBox))]
    [InlineData(typeof(RadioButton))]
    public void Le_libelle_long_d_une_case_passe_a_la_ligne_au_lieu_de_sortir_de_l_ecran(Type typeCase)
    {
        var libelle = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap, Text = "J'ai lu les conditions d'utilisation de GénieSchool et je les accepte, sans exception." };
        var caseACocher = (ContentControl)Activator.CreateInstance(typeCase)!;
        caseACocher.Content = libelle;
        var fenetre = new Window { Width = 260, Height = 200, Content = new StackPanel { Children = { caseACocher } } };
        fenetre.Show();
        fenetre.CaptureRenderedFrame();

        var droite = libelle.TranslatePoint(new Point(libelle.Bounds.Width, 0), fenetre)!.Value.X;
        Assert.True(droite <= 260.5, $"Le libellé déborde ({droite:0} px pour 260).");
        Assert.True(libelle.Bounds.Height > libelle.FontSize * 2, "Le libellé aurait dû passer à la ligne.");
    }
}
