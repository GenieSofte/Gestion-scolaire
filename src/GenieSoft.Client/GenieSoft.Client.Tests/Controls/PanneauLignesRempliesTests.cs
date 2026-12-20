using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests.Controls;

/// <summary>Le panneau du tableau des notes (RAPPORT.md §239) : les matières toujours montrées, puis autant de lignes vides entières que
/// la hauteur reçue en contient ; le reste, moins d'une ligne, est partagé entre les lignes montrées, qui finissent au bas du panneau.
/// Les lignes vides en trop sont rangées sous le bas, où le panneau les rogne.</summary>
public class PanneauLignesRempliesTests
{
    [AvaloniaFact]
    public void Les_lignes_vides_comblent_la_hauteur_et_le_reste_est_partage()
    {
        var panneau = Panneau(184);

        Assert.Equal(70, panneau.DesiredSize.Height); // à la mesure, seules les matières comptent
        // 30 + 40 + 5 lignes vides de 20 = 170 : les 14 px de reste font 2 px de plus à chacune des 7 lignes montrées.
        Assert.Equal<double>([0, 32, 74, 96, 118, 140, 162, 184, 184], panneau.Children.Select(l => l.Bounds.Top));
        Assert.Equal<double>([32, 42, 22, 22, 22, 22, 22, 20, 20], panneau.Children.Select(l => l.Bounds.Height));
        Assert.True(panneau.ClipToBounds);
    }

    [AvaloniaFact]
    public void Sans_place_les_matieres_gardent_leur_hauteur_et_aucune_ligne_vide_n_est_montree()
    {
        var panneau = Panneau(50);

        Assert.Equal<double>([0, 30, 50, 50, 50, 50, 50, 50, 50], panneau.Children.Select(l => l.Bounds.Top));
        Assert.Equal<double>([30, 40, 20, 20, 20, 20, 20, 20, 20], panneau.Children.Select(l => l.Bounds.Height));
    }

    /// <summary>Deux matières (30 et 40 px) et sept lignes vides (20 px), posées dans la hauteur donnée.</summary>
    private static PanneauLignesRemplies Panneau(double hauteur)
    {
        var panneau = new PanneauLignesRemplies { LignesReelles = 2 };
        // MinHeight et non Height : comme une vraie ligne, la case peut grandir de sa part du reste.
        foreach (var h in new[] { 30, 40, 20, 20, 20, 20, 20, 20, 20 }) panneau.Children.Add(new Border { MinHeight = h });
        panneau.Measure(new Size(100, double.PositiveInfinity));
        panneau.Arrange(new Rect(0, 0, 100, hauteur));
        return panneau;
    }
}
