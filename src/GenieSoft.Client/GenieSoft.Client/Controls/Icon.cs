using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Icône vectorielle rendue au trait, fidèle au rendu SVG de la maquette
/// (design-system.css : fill:none; stroke:currentColor; stroke-width:1.75;
/// stroke-linecap:round; stroke-linejoin:round).
///
/// Le gabarit met une zone de dessin de 24×24 à l'échelle demandée via un
/// Viewbox : l'épaisseur du trait suit la même mise à l'échelle que dans un
/// SVG, ce qui préserve exactement les proportions d'origine.
/// </summary>
public class Icon : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<Icon, Geometry?>(nameof(Data));

    /// <summary>
    /// Éléments à remplir plutôt qu'à tracer — les 6 icônes qui portent un
    /// point plein. Nulle pour les 51 autres.
    /// </summary>
    public static readonly StyledProperty<Geometry?> SolidDataProperty =
        AvaloniaProperty.Register<Icon, Geometry?>(nameof(SolidData));

    /// <summary>Côté de l'icône en pixels. Défaut 20 = tokens.css --icon-md.</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<Icon, double>(nameof(Size), defaultValue: 20d);

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public Geometry? SolidData
    {
        get => GetValue(SolidDataProperty);
        set => SetValue(SolidDataProperty, value);
    }

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }
}
