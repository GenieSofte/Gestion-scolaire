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
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>Rendu réel de l'écran de verrouillage avec l'œil du mot de passe : le bouton reste dans le champ à toutes les largeurs.
/// Les captures vont dans CAPTURES_VERROUILLAGE si la variable est posée (jamais dans le dépôt).</summary>
[Collection("État applicatif statique séquentiel")]
public class VerrouillageRenduTests
{
    private sealed class Reverification : IServiceReverificationMotDePasse
    {
        public Task<ResultatReverification> VerifierAsync(string motDePasse, CancellationToken ct) =>
            Task.FromResult(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 2));
    }

    private static void Enregistrer(WriteableBitmap image, string nom)
    {
        var dossier = Environment.GetEnvironmentVariable("CAPTURES_VERROUILLAGE");
        if (string.IsNullOrEmpty(dossier)) return;
        Directory.CreateDirectory(dossier);
        image.Save(Path.Combine(dossier, nom), PngBitmapEncoderOptions.Default);
    }

    [AvaloniaTheory]
    [InlineData(1100, 720)]
    [InlineData(1280, 800)]
    [InlineData(1500, 900)]
    [InlineData(390, 780)]
    public async Task L_oeil_reste_dans_le_champ_et_affiche_le_mot_de_passe(double largeur, double hauteur)
    {
        var vm = new VerrouillageViewModel(new Reverification(), "Diallo Aminata Mahamadou Abdoulaye") { MotDePasse = "Ecole2026!" };
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = new VerrouillageView { DataContext = vm } };
        fenetre.Show();
        try
        {
            var champ = fenetre.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "ChampMotDePasse");
            var oeil = fenetre.GetVisualDescendants().OfType<Button>().Single(b => b.Command == vm.BasculerVisibiliteMotDePasseCommand);
            Assert.Equal('•', champ.PasswordChar);
            var masque = fenetre.CaptureRenderedFrame();
            Assert.True(CaptureHeadless.NombreDeCouleurs(masque!) > 50, "L'écran n'a pas été rendu.");
            Enregistrer(masque!, $"verrouillage-masque-{largeur:0}.png");

            var gauche = oeil.TranslatePoint(new Point(0, 0), champ)!.Value;
            var droite = oeil.TranslatePoint(new Point(oeil.Bounds.Width, oeil.Bounds.Height), champ)!.Value;
            Assert.True(gauche.X >= 0 && gauche.Y >= 0 && droite.X <= champ.Bounds.Width + 0.5 && droite.Y <= champ.Bounds.Height + 0.5,
                $"L'œil sort du champ ({gauche.X:0},{gauche.Y:0} → {droite.X:0},{droite.Y:0} pour {champ.Bounds.Width:0}×{champ.Bounds.Height:0}).");

            vm.BasculerVisibiliteMotDePasseCommand.Execute(null);
            Assert.Equal('\0', champ.PasswordChar);
            Enregistrer(fenetre.CaptureRenderedFrame()!, $"verrouillage-visible-{largeur:0}.png");

            await vm.DeverrouillerCommand.ExecuteAsync(null);
            Assert.Equal('•', champ.PasswordChar); // remasqué après l'essai
        }
        finally
        {
            fenetre.Close();
        }
    }
}
