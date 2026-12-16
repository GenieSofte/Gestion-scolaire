using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Réalise RÉELLEMENT l'onglet Paramètres › Carte scolaire (RAPPORT.md §230) dans une fenêtre sans affichage : pastilles, « Autre
/// couleur… », filigrane, aperçu et impression d'essai, aux trois largeurs de référence et sur un écran étroit.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresCarteScolaireVuesTests : IDisposable
{
    public ParametresCarteScolaireVuesTests()
    {
        SessionUtilisateur.Fermer();
        ProfilEnseignement.Definir(null); // sinon lecture de la base réelle, jamais terminée ici
    }

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ProfilEnseignement.Oublier();
    }

    private static async Task<(ParametresGeneralViewModel Vm, ParametresCarteScolaireView Vue, Window Fenetre)> RealiserAsync(
        double largeur, double hauteur, string? logo, params string[] permissions)
    {
        if (permissions.Length > 0) SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur Test", permissions);
        var vm = new ParametresGeneralViewModel(new FauxEtablissement());
        for (var i = 0; i < 300 && vm.EstEnCoursChargementIdentite; i++) await Task.Delay(10);
        vm.LogoUrl = logo;
        var vue = new ParametresCarteScolaireView { DataContext = vm };
        var fenetre = new Window { Width = largeur, Height = hauteur, Content = vue };
        fenetre.Show();
        Remesurer(fenetre);
        return (vm, vue, fenetre);
    }

    // Deux passes : les ItemsControl réalisent leurs conteneurs à la première, qui sont mesurés à la seconde.
    private static void Remesurer(Window fenetre)
    {
        for (var i = 0; i < 2; i++) fenetre.UpdateLayout();
    }

    private static T Nomme<T>(Control vue, string nom) where T : Control =>
        vue.GetVisualDescendants().OfType<T>().Single(c => c.Name == nom);

    private static Button[] Pastilles(Control vue) =>
        vue.GetVisualDescendants().OfType<Button>().Where(b => b.Width == 44 && b.IsEffectivelyVisible).ToArray();

    [AvaloniaTheory]
    [InlineData(1100, 1000)]
    [InlineData(1280, 1000)]
    [InlineData(1500, 1000)]
    [InlineData(700, 1900)]
    public async Task Couleurs_filigrane_et_apercu_s_affichent_et_tiennent_dans_la_largeur(double largeur, double hauteur)
    {
        var (vm, vue, fenetre) = await RealiserAsync(largeur, hauteur, LogosDeTest.Ecusson(),
            CodesPermission.EtablissementConsulter, CodesPermission.EtablissementModifier);
        try
        {
            Assert.NotEmpty(vm.CouleursDuLogo);
            Assert.Equal(12 + vm.CouleursDuLogo.Count, Pastilles(vue).Length);

            // Le code couleur reste caché derrière « Autre couleur… ».
            var champ = Nomme<TextBox>(vue, "CouleurLibre");
            Assert.False(champ.IsEffectivelyVisible);
            Nomme<Button>(vue, "AutreCouleur").Command!.Execute(null);
            Remesurer(fenetre);
            Assert.True(champ.IsEffectivelyVisible);

            var filigrane = Nomme<CheckBox>(vue, "FiligraneCarte");
            Assert.True(filigrane.IsEffectivelyVisible);
            Assert.True(filigrane.IsChecked);

            var apercu = Nomme<Viewbox>(vue, "ApercuCarte");
            var imprimer = Nomme<Button>(vue, "ImprimerCarteEssai");
            Assert.True(apercu.IsEffectivelyVisible && apercu.Bounds.Width > 300, $"Aperçu de {apercu.Bounds.Width:0} px.");
            Assert.True(imprimer.IsEffectivelyVisible && imprimer.IsEnabled);
            Assert.True(vm.CarteApercu!.AUnLogoEnTete && vm.CarteApercu.AUnFiligrane);

            foreach (var controle in new Control[] { apercu, champ, filigrane, imprimer, Pastilles(vue).Last(), Nomme<Grid>(vue, "LogoCarte") })
            {
                var droite = controle.TranslatePoint(new Point(controle.Bounds.Width, 0), fenetre)!.Value.X;
                Assert.True(droite <= largeur + 0.5, $"{controle.Name ?? controle.GetType().Name} déborde à droite ({droite:0} px pour {largeur:0}).");
            }

            // Élève piège : sans photo.
            vue.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, ElevesApercuCarte.SansPhoto)).IsChecked = true;
            Assert.Equal(ElevesApercuCarte.SansPhoto, vm.EleveApercu);
            Assert.Null(vm.CarteApercu!.Photo);

            vm.EleveApercu = ElevesApercuCarte.Type;
            Remesurer(fenetre);
            var dossier = Environment.GetEnvironmentVariable("CAPTURES_PARAMETRES");
            if (!string.IsNullOrEmpty(dossier))
            {
                System.IO.Directory.CreateDirectory(dossier);
                fenetre.CaptureRenderedFrame()!.Save(System.IO.Path.Combine(dossier, $"carte-scolaire-{largeur:0}.png"));
            }
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task Sans_logo_la_carte_garde_les_initiales_et_le_filigrane_ne_se_propose_pas()
    {
        var (vm, vue, fenetre) = await RealiserAsync(1280, 1000, logo: null);
        try
        {
            Assert.False(Nomme<CheckBox>(vue, "FiligraneCarte").IsEffectivelyVisible);
            Assert.Equal(12, Pastilles(vue).Length);
            Assert.True(vm.CarteApercu!.AUnePastille);
            Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible
                && t.Text == "Pas encore de logo : la carte affiche les initiales de l'école à sa place.");
        }
        finally { fenetre.Close(); }
    }

    [AvaloniaFact]
    public async Task En_lecture_seule_rien_ne_se_modifie_mais_l_apercu_et_l_essai_restent()
    {
        var (_, vue, fenetre) = await RealiserAsync(1280, 1000, LogosDeTest.DeuxCouleurs(), CodesPermission.EtablissementConsulter);
        try
        {
            Assert.Contains(vue.GetVisualDescendants().OfType<GenieSoft.Client.Controls.Banner>(), b => b.IsEffectivelyVisible && b.Title == "Lecture seule");
            Assert.All(Pastilles(vue), b => Assert.False(b.IsEffectivelyEnabled));
            Assert.False(Nomme<CheckBox>(vue, "FiligraneCarte").IsEffectivelyEnabled);
            Assert.True(Nomme<Viewbox>(vue, "ApercuCarte").IsEffectivelyVisible);
            Assert.True(Nomme<Button>(vue, "ImprimerCarteEssai").IsEffectivelyEnabled);
        }
        finally { fenetre.Close(); }
    }
}
