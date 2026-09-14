using Avalonia;
using Avalonia.Controls.Primitives;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Anneau ouvert qui tourne, indiquant une attente. Deux tailles coexistent
/// dans la maquette et ne sont pas unifiées : 18 pour le rouet autonome
/// (design-system.css section 12), 16 pour celui logé dans un bouton en
/// chargement (section 5). La couleur du trait suit Foreground.
/// </summary>
public class Spinner : TemplatedControl
{
    /// <summary>Diamètre en pixels. Défaut 18, la valeur de la section 12.</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<Spinner, double>(nameof(Size), defaultValue: 18d);

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }
}
