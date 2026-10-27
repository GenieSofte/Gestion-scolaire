using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>Rendu réel de l'écran de rattachement (2026-10-28) : saisie du code puis confirmation de l'école, boutons à l'écran sur un grand
/// écran comme sur un téléphone. Les captures vont dans CAPTURES_RATTACHEMENT si la variable est posée.</summary>
[Collection("État applicatif statique séquentiel")]
public class RattachementPosteRenduTests
{
    private sealed class EcoleConnue : IServiceRattachementPoste
    {
        public Task<EcoleRattachement> TrouverEcoleAsync(string code, CancellationToken ct) =>
            Task.FromResult(new EcoleRattachement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", "Maradi"));
    }

    public RattachementPosteRenduTests() => ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

    private static void Enregistrer(WriteableBitmap image, string nom)
    {
        var dossier = Environment.GetEnvironmentVariable("CAPTURES_RATTACHEMENT");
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
    [InlineData(1280, 800, "ordinateur")]
    [InlineData(390, 780, "telephone")]
    public async Task Le_code_puis_l_ecole_trouvee_restent_a_l_ecran(double largeur, double hauteur, string format)
    {
        var vm = new RattachementPosteViewModel(new EcoleConnue(), _ => { }) { Code = "K7PM-4XQ2" };
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = new RattachementPosteView { DataContext = vm } };
        fenetre.Show();
        try
        {
            var saisie = fenetre.CaptureRenderedFrame();
            Assert.True(CaptureHeadless.NombreDeCouleurs(saisie!) > 50, "L'écran n'a pas été rendu.");
            BoutonVisible(fenetre, "Rechercher l'école");
            Enregistrer(saisie!, $"rattachement-code-{format}.png");

            await vm.RechercherCommand.ExecuteAsync(null);
            var confirmation = fenetre.CaptureRenderedFrame();

            BoutonVisible(fenetre, "Oui, c'est mon école");
            BoutonVisible(fenetre, "Ce n'est pas mon école — saisir un autre code");
            Enregistrer(confirmation!, $"rattachement-ecole-{format}.png");
        }
        finally
        {
            fenetre.Close();
        }
    }
}
