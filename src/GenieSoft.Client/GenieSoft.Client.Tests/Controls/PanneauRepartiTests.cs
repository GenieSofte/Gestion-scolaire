using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Controls;
using Xunit;

namespace GenieSoft.Client.Tests.Controls;

/// <summary>Le panneau des données de la carte scolaire (2026-12-21) : la place libre est partagée en écarts égaux, demi-écart en haut et en
/// bas, donc le bloc est centré ; sans place libre, les lignes restent serrées à l'espacement minimal, depuis le haut.</summary>
public class PanneauRepartiTests
{
    [AvaloniaFact]
    public void La_place_libre_est_partagee_et_le_bloc_centre()
    {
        // 3 lignes de 20 dans 90 : 30 de libre, écart de 10, 5 en haut et en bas.
        var panneau = Panneau(90, 20, 20, 20);

        Assert.Equal<double>([5, 35, 65], panneau.Children.Select(l => l.Bounds.Top));
    }

    [AvaloniaFact]
    public void Sans_place_libre_les_lignes_restent_serrees_depuis_le_haut()
    {
        var panneau = Panneau(50, 30, 30, 30);

        Assert.Equal(94, panneau.DesiredSize.Height); // 90 + 2 espacements de 2
        Assert.Equal<double>([0, 32, 64], panneau.Children.Select(l => l.Bounds.Top));
    }

    private static PanneauReparti Panneau(double minimum, params double[] hauteurs)
    {
        var panneau = new PanneauReparti { Espacement = 2, MinHeight = minimum, Width = 100 };
        foreach (var h in hauteurs)
        {
            panneau.Children.Add(new Border { Height = h });
        }

        panneau.Measure(Size.Infinity);
        panneau.Arrange(new Rect(panneau.DesiredSize));
        return panneau;
    }
}
