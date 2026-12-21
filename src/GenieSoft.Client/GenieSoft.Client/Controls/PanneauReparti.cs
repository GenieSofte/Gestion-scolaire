using System;
using Avalonia;
using Avalonia.Controls;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Pile verticale qui partage la place libre (demande du 2026-12-21, carte scolaire) : sous <see cref="Layoutable.MinHeight"/>, les lignes
/// s'écartent toutes du même écart, avec un demi-écart en haut et en bas, donc le bloc se centre sur sa hauteur ; sans place libre, elles
/// restent serrées à <see cref="Espacement"/>, comme une StackPanel.
/// </summary>
public sealed class PanneauReparti : Panel
{
    public static readonly StyledProperty<double> EspacementProperty =
        AvaloniaProperty.Register<PanneauReparti, double>(nameof(Espacement));

    static PanneauReparti() => AffectsMeasure<PanneauReparti>(EspacementProperty);

    /// <summary>L'écart minimal entre deux lignes.</summary>
    public double Espacement
    {
        get => GetValue(EspacementProperty);
        set => SetValue(EspacementProperty, value);
    }

    protected override Size MeasureOverride(Size disponible)
    {
        double largeur = 0, hauteur = 0;
        foreach (var enfant in Children)
        {
            enfant.Measure(new Size(disponible.Width, double.PositiveInfinity));
            largeur = Math.Max(largeur, enfant.DesiredSize.Width);
            hauteur += enfant.DesiredSize.Height;
        }

        return new Size(largeur, hauteur + Espacement * Math.Max(0, Children.Count - 1));
    }

    protected override Size ArrangeOverride(Size finale)
    {
        double contenu = 0;
        foreach (var enfant in Children)
        {
            contenu += enfant.DesiredSize.Height;
        }

        var n = Children.Count;
        var ecart = n == 0 ? 0 : Math.Max(Espacement, (finale.Height - contenu) / n);
        // Serré (écart minimal) : pas de demi-écart en haut, le bloc part du haut comme avant.
        var y = ecart > Espacement ? ecart / 2 : 0;
        foreach (var enfant in Children)
        {
            enfant.Arrange(new Rect(0, y, finale.Width, enfant.DesiredSize.Height));
            y += enfant.DesiredSize.Height + ecart;
        }

        return finale;
    }
}
