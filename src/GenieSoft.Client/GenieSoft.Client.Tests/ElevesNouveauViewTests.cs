using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.Views.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Régression RAPPORT.md §39 : ElevesNouveauView est le premier écran du
/// projet à poser un x:Name ET à l'utiliser depuis le code-behind. Le champ
/// généré par Avalonia.Generators.NameGenerator ("FilArianeControle") n'est
/// rempli que par SA PROPRE surcharge InitializeComponent(bool loadXaml =
/// true) — or tous les écrans du projet (même celui-ci) définissent leur
/// propre InitializeComponent() sans paramètre, qui est la surcharge que le
/// compilateur résout pour l'appel non paramétré dans le constructeur.
/// Celle du générateur ne s'exécute donc jamais, et le champ restait `null` :
/// planté en NullReferenceException à la toute première ouverture de l'écran
/// (jamais détecté par les tests du ViewModel seul, qui ne construisent
/// jamais la Vue). Ce test construit réellement la Vue puis clique
/// physiquement le maillon "Élèves" pour prouver que l'abonnement a bien
/// lieu de bout en bout.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesNouveauViewTests
{
    [AvaloniaFact]
    public void LeMaillonElevesDuFilArianeDemandeLaNavigationVersLaListe()
    {
        SessionUtilisateur.Fermer();
        try
        {
            // Plante avant le correctif (NullReferenceException dans le
            // constructeur, avant même d'atteindre cette ligne).
            var vue = new ElevesNouveauView();

            var fenetre = new Window { Width = 900, Height = 700, Content = vue };
            fenetre.Show();
            fenetre.Measure(new Size(900, 700));
            fenetre.Arrange(new Rect(0, 0, 900, 700));

            var filAriane = vue.FindControl<Breadcrumb>("FilArianeControle");
            Assert.NotNull(filAriane);

            var maillonEleves = filAriane!.GetVisualDescendants()
                .OfType<TextBlock>()
                .FirstOrDefault(t => t.Text == "Élèves")
                ?.GetVisualAncestors()
                .OfType<Border>()
                .FirstOrDefault(b => b.Classes.Contains("lien"));
            Assert.True(maillonEleves is not null,
                "Aucun maillon \"Élèves\" (Border de classe \"lien\") trouvé dans le fil d'Ariane réalisé.");

            var origine = maillonEleves!.TranslatePoint(new Point(0, 0), fenetre)!.Value;
            var centre = origine + new Point(maillonEleves.Bounds.Width / 2, maillonEleves.Bounds.Height / 2);

            string? cleDemandee = null;
            Assert.True(vue.DataContext is ElevesNouveauViewModel, "DataContext par défaut attendu : un vrai ElevesNouveauViewModel.");
            ((ElevesNouveauViewModel)vue.DataContext!).NavigationDemandee += (_, cle) => cleDemandee = cle;

            fenetre.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
            fenetre.MouseUp(centre, MouseButton.Left, RawInputModifiers.None);

            Assert.Equal("eleves", cleDemandee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
