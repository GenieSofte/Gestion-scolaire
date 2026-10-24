using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views.Auth;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Ce que le champ AFFICHE réellement, pas seulement la propriété du TextBox. Bug du 2026-10-24 : le gabarit TextBox du projet (Champs.axaml) ne
/// transmettait pas PasswordChar au TextPresenter, donc tout mot de passe s'affichait en clair et l'œil semblait sans effet — alors que les tests
/// existants, qui ne lisaient que TextBox.PasswordChar, passaient. Les clics sont de vrais clics souris : ils déplacent le focus comme dans l'application.</summary>
[Collection("État applicatif statique séquentiel")]
public class MasquageMotDePasseTests
{
    private const string Secret = "Secret-2026-x";

    private static string TexteAffiche(TextBox saisie)
    {
        var presentateur = saisie.GetVisualDescendants().OfType<TextPresenter>().Single();
        return string.Concat(presentateur.TextLayout.TextLines.SelectMany(l => l.TextRuns).Select(r => r.Text.ToString()));
    }

    private static void Remesurer(Window fenetre)
    {
        for (var i = 0; i < 3; i++)
        {
            fenetre.UpdateLayout();
        }
    }

    private static void Cliquer(Window fenetre, Visual cible)
    {
        var centre = cible.TranslatePoint(new Point(cible.Bounds.Width / 2, cible.Bounds.Height / 2), fenetre)!.Value;
        fenetre.MouseDown(centre, MouseButton.Left);
        fenetre.MouseUp(centre, MouseButton.Left);
        Remesurer(fenetre);
    }

    private static void VerifierBascule(Window fenetre, TextBox saisie, Button oeil)
    {
        Assert.Equal(new string('•', Secret.Length), TexteAffiche(saisie));

        Cliquer(fenetre, saisie);
        Cliquer(fenetre, oeil);
        Assert.Equal(Secret, TexteAffiche(saisie));

        Cliquer(fenetre, oeil);
        Assert.Equal(new string('•', Secret.Length), TexteAffiche(saisie));
    }

    [AvaloniaFact]
    public void Connexion_masque_le_mot_de_passe_et_l_oeil_le_revele_puis_le_remasque()
    {
        var vue = new ConnexionView();
        var fenetre = new Window { Width = 1200, Height = 900, Content = vue };
        fenetre.Show();
        try
        {
            var vm = (ConnexionViewModel)vue.DataContext!;
            vm.MotDePasse = Secret;
            Remesurer(fenetre);

            var saisie = vue.GetVisualDescendants().OfType<TextBox>().Single(t => t.Text == Secret);
            var oeil = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.BasculerVisibiliteMotDePasseCommand));
            VerifierBascule(fenetre, saisie, oeil);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void Mot_de_passe_oublie_masque_le_nouveau_mot_de_passe_et_l_oeil_le_revele_puis_le_remasque()
    {
        var vue = new MotDePasseOublieView();
        var fenetre = new Window { Width = 1200, Height = 900, Content = vue };
        fenetre.Show();
        try
        {
            var vm = (MotDePasseOublieViewModel)vue.DataContext!;
            vm.EtapeReset = true;
            vm.NouveauMotDePasse = Secret;
            Remesurer(fenetre);

            var saisie = vue.GetVisualDescendants().OfType<TextBox>().Single(t => t.IsEffectivelyVisible && t.Text == Secret);
            var oeil = vue.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vm.BasculerVisibiliteNouveauMotDePasseCommand));
            VerifierBascule(fenetre, saisie, oeil);
        }
        finally
        {
            fenetre.Close();
        }
    }

    /// <summary>Le correctif est dans le gabarit commun : n'importe quel TextBox avec un PasswordChar doit masquer à l'écran.</summary>
    [AvaloniaFact]
    public void Tout_champ_avec_un_caractere_de_masquage_masque_reellement_l_affichage()
    {
        var saisie = new TextBox { Text = Secret, PasswordChar = '•' };
        var fenetre = new Window { Width = 400, Height = 200, Content = saisie };
        fenetre.Show();
        try
        {
            Remesurer(fenetre);
            Assert.Equal(new string('•', Secret.Length), TexteAffiche(saisie));
        }
        finally
        {
            fenetre.Close();
        }
    }
}
