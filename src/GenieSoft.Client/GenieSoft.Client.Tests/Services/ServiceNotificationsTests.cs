using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceNotificationsTests
{
    private static ServiceNotifications Neuf() => (ServiceNotifications)Activator.CreateInstance(typeof(ServiceNotifications), true)!;

    [AvaloniaFact]
    public async Task Un_succes_disparait_seul_et_une_erreur_reste()
    {
        var service = Neuf();
        service.DureeSucces = TimeSpan.FromMilliseconds(50);

        service.Succes("L'élève a été archivé.");
        var erreur = service.Echec("L'archivage n'a pas abouti.");
        await Task.Delay(400);

        Assert.Equal([erreur], service.Actives);
    }

    [AvaloniaFact]
    public async Task Reessayer_retire_l_erreur_et_relance_l_action()
    {
        var service = Neuf();
        var relances = 0;
        var erreur = service.Echec(new InvalidOperationException("SQLite Error 5: database is locked"), () => { relances++; return Task.CompletedTask; });

        Assert.DoesNotContain("SQLite", erreur.Message); // jamais de détail technique
        Assert.True(erreur.PeutReessayer);
        await erreur.ReessayerCommand.ExecuteAsync(null);

        Assert.Equal(1, relances);
        Assert.Empty(service.Actives);
    }

    [AvaloniaFact]
    public async Task Annuler_reste_8_secondes_et_un_echec_du_retour_en_arriere_s_affiche()
    {
        var service = Neuf();
        service.DureeSucces = TimeSpan.FromMilliseconds(20);
        var archivage = service.Succes("La classe 6e A a été archivée.", () => throw new InvalidOperationException("SQLite"));
        await Task.Delay(200);
        Assert.Contains(archivage, service.Actives); // pas retirée après la durée d'un succès simple

        await archivage.AnnulerCommand.ExecuteAsync(null);

        var erreur = Assert.Single(service.Actives);
        Assert.True(erreur.EstErreur);
        Assert.DoesNotContain("SQLite", erreur.Message);
    }

    [AvaloniaFact]
    public void Un_message_metier_est_garde_et_la_pile_reste_courte()
    {
        var service = Neuf();
        Assert.Equal("Classe pleine.", service.Echec(new DomainException("Classe pleine.")).Message);
        service.Echec("Classe pleine.");
        Assert.Single(service.Actives); // pas de doublon
        for (var i = 0; i < 5; i++) service.Echec($"Erreur {i}");
        Assert.Equal(3, service.Actives.Count);
        Assert.Equal("Erreur 4", service.Actives[^1].Message);
    }

    [AvaloniaTheory]
    [InlineData(1100, 720)]
    [InlineData(1280, 800)]
    [InlineData(1500, 900)]
    [InlineData(700, 600)]
    public void La_pile_tient_dans_la_fenetre_avec_un_long_message(double largeur, double hauteur)
    {
        var service = ServiceNotifications.Instance;
        service.Actives.Clear();
        service.Succes("Le dossier de Diallo Aminata Mahamadou Abdoulaye a été mis à jour.");
        service.Echec("L'archivage de Diallo Aminata Mahamadou Abdoulaye n'a pas pu être enregistré. Vos données locales restent en sécurité — réessayez dans quelques instants.", () => Task.CompletedTask);
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = new GenieSoft.Client.Views.MainView() };
        fenetre.Show();
        try
        {
            var pile = fenetre.GetVisualDescendants().OfType<ItemsControl>().Single(i => i.Name == "Notifications");
            var cartes = pile.GetVisualDescendants().OfType<Border>().Where(b => b.Width == 340).ToList();
            Assert.Equal(2, cartes.Count);
            foreach (var carte in cartes)
            {
                var basDroit = carte.TranslatePoint(new Point(carte.Bounds.Width, carte.Bounds.Height), fenetre)!.Value;
                Assert.True(basDroit.X <= largeur && basDroit.Y <= hauteur, $"Notification hors fenêtre : {basDroit}");
            }
            Assert.Contains(pile.GetVisualDescendants().OfType<Button>(), b => Equals(b.Content, "Réessayer") && b.IsVisible);
            var image = fenetre.CaptureRenderedFrame()!;
            var dossier = Environment.GetEnvironmentVariable("CAPTURES_NOTIFICATIONS");
            if (!string.IsNullOrEmpty(dossier))
            {
                Directory.CreateDirectory(dossier);
                image.Save(Path.Combine(dossier, $"notifications-{largeur:0}.png"), PngBitmapEncoderOptions.Default);
            }
        }
        finally
        {
            // La pile reste abonnée à la liste partagée après Close : sans ce détachement, les tests suivants la modifient hors fil.
            foreach (var pile in fenetre.GetVisualDescendants().OfType<ItemsControl>().Where(i => i.Name == "Notifications").ToList()) pile.ItemsSource = null;
            fenetre.Close();
            service.Actives.Clear();
        }
    }
}
