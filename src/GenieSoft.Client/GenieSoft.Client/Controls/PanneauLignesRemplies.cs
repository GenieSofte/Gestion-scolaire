using System;
using Avalonia;
using Avalonia.Controls;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Pile de lignes qui remplit toute la hauteur reçue, comme le tableau d'un bulletin imprimé (RAPPORT.md §239). Les
/// <see cref="LignesReelles"/> premiers enfants (les matières) sont toujours montrés ; les suivants, des lignes vides identiques, ne le
/// sont qu'autant qu'ils tiennent en entier. Le reste, moins d'une ligne, est partagé entre toutes les lignes montrées : le tableau
/// touche toujours ce qui le suit. À la mesure, seules les matières comptent : le panneau prend la place qu'on lui laisse, sans en
/// réclamer davantage.
/// </summary>
public sealed class PanneauLignesRemplies : Panel
{
    public static readonly StyledProperty<int> LignesReellesProperty =
        AvaloniaProperty.Register<PanneauLignesRemplies, int>(nameof(LignesReelles));

    static PanneauLignesRemplies() => AffectsMeasure<PanneauLignesRemplies>(LignesReellesProperty);

    // Les lignes vides en trop sont rangées sous le bas du panneau : rognées, elles ne se dessinent pas.
    public PanneauLignesRemplies() => ClipToBounds = true;

    /// <summary>Le nombre de premiers enfants toujours montrés, à leur hauteur ; les suivants sont des lignes vides.</summary>
    public int LignesReelles
    {
        get => GetValue(LignesReellesProperty);
        set => SetValue(LignesReellesProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double largeur = 0, hauteur = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            var ligne = Children[i];
            ligne.Measure(availableSize.WithHeight(double.PositiveInfinity));
            largeur = Math.Max(largeur, ligne.DesiredSize.Width);
            if (i < LignesReelles) hauteur += ligne.DesiredSize.Height;
        }

        return new Size(largeur, hauteur);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var reelles = Math.Min(LignesReelles, Children.Count);
        double occupee = 0;
        for (var i = 0; i < reelles; i++) occupee += Children[i].DesiredSize.Height;

        var vide = reelles < Children.Count ? Children[reelles].DesiredSize.Height : 0;
        var vides = vide > 0 ? Math.Clamp((int)((finalSize.Height - occupee) / vide), 0, Children.Count - reelles) : 0;
        var montrees = reelles + vides;
        var surplus = montrees > 0 ? Math.Max(0, finalSize.Height - occupee - vides * vide) / montrees : 0;

        var y = 0.0;
        for (var i = 0; i < Children.Count; i++)
        {
            if (i < montrees)
            {
                var hauteur = Children[i].DesiredSize.Height + surplus;
                Children[i].Arrange(new Rect(0, y, finalSize.Width, hauteur));
                y += hauteur;
            }
            else
            {
                Children[i].Arrange(new Rect(0, finalSize.Height, finalSize.Width, vide));
            }
        }

        return finalSize;
    }
}
