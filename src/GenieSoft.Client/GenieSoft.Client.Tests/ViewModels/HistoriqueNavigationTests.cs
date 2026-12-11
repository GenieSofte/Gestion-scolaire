using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Avalonia.Threading;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels;

/// <summary>Tâche 5 : flèche ← et Alt+← — retour à l'écran du menu précédent ; l'historique repart à zéro hors de l'application.</summary>
[Collection("État applicatif statique séquentiel")]
public class HistoriqueNavigationTests : IDisposable
{
    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task AttendreAsync(MainViewModel principal, string navActif)
    {
        for (var i = 0; i < 200 && (principal.EcranActuel as AppShell)?.NavActif != navActif; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(navActif, Assert.IsType<AppShell>(principal.EcranActuel).NavActif);
    }

    [AvaloniaFact]
    public async Task La_fleche_ramene_a_l_ecran_precedent_et_n_apparait_qu_avec_un_historique()
    {
        GenieSoft.Client.Tests.Services.ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Admin", ["classe.consulter", "matiere.consulter"]);
        var principal = new MainViewModel();
        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Classes");
        var depart = Assert.IsType<AppShell>(principal.EcranActuel);
        Assert.False(depart.PeutRevenir);

        depart.NaviguerCommand.Execute("matieres");
        await AttendreAsync(principal, "matieres");
        var matieres = Assert.IsType<AppShell>(principal.EcranActuel);
        Assert.True(matieres.PeutRevenir);

        matieres.RevenirCommand.Execute(null);
        await AttendreAsync(principal, "classes");
        Assert.False(principal.PeutRevenir);

        // Alt+← passe par la même commande : sans historique, elle ne fait rien.
        await principal.RevenirCommand.ExecuteAsync(null);
        Assert.Equal("classes", Assert.IsType<AppShell>(principal.EcranActuel).NavActif);
    }

    [AvaloniaFact]
    public async Task Revenir_a_l_ecran_de_connexion_vide_l_historique()
    {
        GenieSoft.Client.Tests.Services.ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Admin", ["classe.consulter", "matiere.consulter"]);
        var principal = new MainViewModel();
        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Classes");
        Assert.IsType<AppShell>(principal.EcranActuel).NaviguerCommand.Execute("matieres");
        await AttendreAsync(principal, "matieres");
        Assert.True(principal.PeutRevenir);

        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Connexion");

        Assert.False(principal.PeutRevenir);
    }

    [AvaloniaTheory]
    [InlineData(1100)]
    [InlineData(1280)]
    [InlineData(1500)]
    [InlineData(900)]
    public void La_fleche_tient_a_cote_de_la_recherche_et_disparait_barre_repliee(double largeur)
    {
        var shell = new AppShell { PeutRevenir = true, Content = new TextBlock { Text = "Contenu" } };
        var fenetre = new Window { Width = largeur, Height = 800, Content = shell };
        fenetre.Show();
        try
        {
            fenetre.UpdateLayout();
            var boutons = shell.GetVisualDescendants().OfType<Button>().ToList();
            var fleche = Assert.Single(boutons, b => AutomationPropertiesNom(b) == "Revenir à l'écran précédent");
            var nom = shell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "GénieSchool");

            Assert.Equal(!shell.EstReplie, fleche.IsEffectivelyVisible);
            if (fleche.IsEffectivelyVisible)
            {
                var gauche = fleche.TranslatePoint(new Point(0, 0), shell)!.Value.X;
                var droite = fleche.TranslatePoint(new Point(fleche.Bounds.Width, 0), shell)!.Value.X;
                var finNom = nom.TranslatePoint(new Point(nom.Bounds.Width, 0), shell)!.Value.X;
                Assert.True(droite <= shell.SidebarLargeur.Value, $"La flèche déborde de la barre latérale ({droite:0} px).");
                Assert.True(finNom < gauche, $"La flèche chevauche le nom ({finNom:0} px / {gauche:0} px).");
            }

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_NAVIGATION");
            if (!string.IsNullOrEmpty(dossier))
            {
                System.IO.Directory.CreateDirectory(dossier);
                fenetre.CaptureRenderedFrame()!.Save(System.IO.Path.Combine(dossier, $"fleche-retour-{largeur:0}.png"));
            }
        }
        finally
        {
            fenetre.Close();
        }
    }

    private static string? AutomationPropertiesNom(Control controle) => Avalonia.Automation.AutomationProperties.GetName(controle);
}
