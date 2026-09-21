using Avalonia;
using Avalonia.Controls.Primitives;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Le cadre commun à tous les écrans (design-system.css:195-201, §4) :
/// surtitre optionnel au-dessus du titre, à gauche, actions à droite,
/// alignés en haut. Le titre réutilise la classe de texte "page-title"
/// (tâche 2, Resources/Text.axaml) plutôt que de reposer TextXl/WeightSemibold
/// à la main.
/// </summary>
public class PageHeader : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<PageHeader, string?>(nameof(Title));

    public static readonly StyledProperty<object?> EyebrowProperty =
        AvaloniaProperty.Register<PageHeader, object?>(nameof(Eyebrow));

    public static readonly StyledProperty<object?> SubtitleProperty =
        AvaloniaProperty.Register<PageHeader, object?>(nameof(Subtitle));

    public static readonly StyledProperty<object?> ActionsProperty =
        AvaloniaProperty.Register<PageHeader, object?>(nameof(Actions));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Rangée libre au-dessus du titre (design-system.css:200,
    /// .page-eyebrow) : souvent une icône suivie d'un court texte, jamais
    /// posée par ce contrôle lui-même — c'est à l'appelant d'assembler le
    /// contenu, comme pour <see cref="Actions"/>.</summary>
    public object? Eyebrow
    {
        get => GetValue(EyebrowProperty);
        set => SetValue(EyebrowProperty, value);
    }

    /// <summary>Ligne libre sous le titre — optionnelle, nulle par défaut.
    /// Avant son ajout, chaque écran qui avait besoin d'un sous-titre
    /// (Paramètres, Carte scolaire, Statistiques) le recomposait à la main
    /// juste après le PageHeader ; ce slot leur évite la duplication.</summary>
    public object? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public object? Actions
    {
        get => GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }
}
