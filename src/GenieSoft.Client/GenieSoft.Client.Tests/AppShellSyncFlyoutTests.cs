using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre le Flyout du pied de sidebar (RAPPORT.md §78, audit équipe
/// pluridisciplinaire) — le Border "sync-status" purement visuel est devenu
/// un Button+Flyout, dont les 2 boutons (Résoudre.../"Voir le détail",
/// "Synchroniser maintenant") relient leur Command via
/// <c>RelativeSource={RelativeSource TemplatedParent}</c> depuis l'intérieur
/// du ControlTemplate d'AppShell — donc, une fois le Flyout ouvert, dans un
/// Popup séparé de l'arbre visuel d'AppShell. Même préoccupation que
/// ParametresViewModelTests.LeMenuDUnNiveauScolaireResoutSaCommandeViaElementName
/// (qui vérifie la résolution via ElementName depuis un Popup), pour un
/// mécanisme de liaison différent (TemplatedParent, jamais vérifié ailleurs
/// dans ce projet) : ce fichier ouvre RÉELLEMENT le Flyout et vérifie que ses
/// boutons exposent bien les mêmes instances de Command qu'AppShell.
///
/// fenetre.Close() obligatoire à la fin de chaque test : AppShell s'abonne à
/// EtatSynchronisation.Changed (statique, partagé par tout le processus de
/// test) dans son constructeur et ne s'en désabonne que depuis
/// OnDetachedFromVisualTree — sans ce Close(), l'instance reste abonnée
/// après la fin du test et un cycle de synchro déclenché PLUS TARD par un
/// tout autre test (ex. ServiceSynchronisationArrierePlanTests, sur un thread
/// sans Dispatcher Avalonia) plante en touchant une AvaloniaProperty depuis
/// le mauvais thread (trouvé en écrivant ce fichier : les 2 tests ci-dessous,
/// sans Close(), faisaient échouer des tests sans rapport ailleurs dans la
/// suite).</summary>
public class AppShellSyncFlyoutTests
{
    private static (AppShell Shell, Button Declencheur, Control ContenuFlyout, Window Fenetre) OuvrirFlyoutSynchro()
    {
        var shell = new AppShell { Content = new TextBlock { Text = "Contenu de démonstration" } };
        var fenetre = new Window { Width = 1200, Height = 900, Content = shell };
        fenetre.Show();
        fenetre.Measure(new Avalonia.Size(1200, 900));
        fenetre.Arrange(new Avalonia.Rect(0, 0, 1200, 900));

        var declencheur = shell.GetVisualDescendants()
            .OfType<Button>()
            .FirstOrDefault(b => b.Classes.Contains("sync-status"));
        Assert.True(declencheur is not null, "Aucun Button \"sync-status\" trouvé dans AppShell.");

        var flyout = (Flyout)declencheur!.Flyout!;
        flyout.ShowAt(declencheur);

        var contenu = flyout.Content as Control;
        Assert.NotNull(contenu);

        return (shell, declencheur, contenu!, fenetre);
    }

    [AvaloniaFact]
    public void LeBoutonSynchroniserMaintenantResoutSaCommandeViaTemplatedParent()
    {
        var (shell, _, contenuFlyout, fenetre) = OuvrirFlyoutSynchro();
        try
        {
            var bouton = contenuFlyout.GetVisualDescendants()
                .OfType<Button>()
                .FirstOrDefault(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Synchroniser maintenant"));

            Assert.True(bouton is not null, "Aucun bouton \"Synchroniser maintenant\" trouvé dans le contenu ouvert du Flyout.");
            Assert.Same(shell.SynchroniserMaintenantCommand, bouton!.Command);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public void LeBoutonVoirLeDetailResoutSaCommandeEtSaDestinationViaTemplatedParent()
    {
        var (shell, _, contenuFlyout, fenetre) = OuvrirFlyoutSynchro();
        try
        {
            var bouton = contenuFlyout.GetVisualDescendants()
                .OfType<Button>()
                .FirstOrDefault(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Voir le détail"));

            Assert.True(bouton is not null, "Aucun bouton \"Voir le détail\" trouvé dans le contenu ouvert du Flyout.");
            Assert.Same(shell.NaviguerCommand, bouton!.Command);
            Assert.Equal("anomalies-synchronisation", bouton!.CommandParameter);
        }
        finally
        {
            fenetre.Close();
        }
    }
}
