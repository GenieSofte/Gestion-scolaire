using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Interruption de la PAGE ENTIÈRE — erreur, accès refusé, quota atteint
/// (design-system.css:615-629). Distinct de <see cref="EmptyState"/> par
/// trois traits, pas de la simple mise en forme : la pastille d'icône fait
/// 96px (Avatar2Xl, contre 48 pour Icon2Xl d'EmptyState) et se teinte par
/// variante (danger/warn/info), le titre est plus grand (TextLg contre
/// TextMd) et une zone <see cref="Meta"/> peut se poser sous les actions,
/// absente d'EmptyState.
/// </summary>
public class LimitState : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<LimitState, Geometry?>(nameof(Icon));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<LimitState, string?>(nameof(Title));

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<LimitState, string?>(nameof(Text));

    public static readonly StyledProperty<object?> ActionsProperty =
        AvaloniaProperty.Register<LimitState, object?>(nameof(Actions));

    public static readonly StyledProperty<object?> MetaProperty =
        AvaloniaProperty.Register<LimitState, object?>(nameof(Meta));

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

    public object? Meta
    {
        get => GetValue(MetaProperty);
        set => SetValue(MetaProperty, value);
    }
}
