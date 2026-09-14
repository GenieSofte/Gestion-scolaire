using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Badge de statut : un point qui suit la couleur du texte (currentColor,
/// design-system.css:333) précédant un libellé (design-system.css:328-340).
///
/// Les six variantes de couleur (design-system.css:334-340) sont posées par
/// classe de style (Classes="success"/"warn"/"danger"/"info"/"neutral"/
/// "honey", voir Resources/Controls/Badge.axaml) plutôt que par une
/// propriété : ce sont des styles CSS, pas un état du contrôle.
/// </summary>
public class Badge : TemplatedControl
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Badge, object?>(nameof(Content));

    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }
}
