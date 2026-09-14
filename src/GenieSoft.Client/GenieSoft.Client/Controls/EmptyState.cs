using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Ce que montre une LISTE quand elle ne renvoie rien (design-system.css:
/// 595-598, commentaire de tête à :615-616 : réservé à l'intérieur d'une
/// liste, jamais à l'interruption d'une page entière — c'est le rôle de
/// <see cref="LimitState"/>, un contrôle distinct malgré la ressemblance).
/// Pastille d'icône à 48px (Icon2Xl), titre en graisse semi-grasse, texte
/// borné à EmptyMax (360) : deux réglages qui n'ont pas d'équivalent dans
/// LimitState (96px, Meta) — voir Resources/Controls/EtatsSysteme.axaml.
/// </summary>
public class EmptyState : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<EmptyState, Geometry?>(nameof(Icon));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<EmptyState, string?>(nameof(Title));

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<EmptyState, string?>(nameof(Text));

    public static readonly StyledProperty<object?> ActionsProperty =
        AvaloniaProperty.Register<EmptyState, object?>(nameof(Actions));

    public Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public object? Actions
    {
        get => GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }
}
