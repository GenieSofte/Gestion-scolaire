using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Carte de chiffre-clé du tableau de bord (design-system.css:355-362,
/// tableau-de-bord.html:108-127) : un libellé et une icône en tête, un gros
/// chiffre (<see cref="Valeur"/>, classe "stat" — <c>text-stat</c> côté
/// maquette), puis une ligne de delta dont la couleur suit
/// <see cref="DeltaVariante"/>.
///
/// <see cref="DeltaVariante"/> est une StyledProperty ordinaire (string?),
/// PAS une Classes de style comme la variante "attention" ci-dessous : c'est
/// une donnée métier (le sens d'une évolution chiffrée), pas un style choisi
/// à l'écriture du XAML — même distinction que NavActif (donnée) contre les
/// classes de couleur de Badge (style), déjà établie ailleurs dans ce projet.
/// "up" -> sage-600, "down" -> danger, toute autre valeur (y compris null)
/// -> InkMutedBrush, exactement design-system.css:358-359 (.is-up/.is-down)
/// où l'absence des deux classes laisse le delta dans sa couleur de base
/// (text-muted côté HTML, ex. "1 238 sur 1 284 élèves").
///
/// La variante "attention" (design-system.css:362, .stat-card--attention)
/// se pose par Classes="attention" sur l'instance, comme le reste des
/// variantes de couleur du projet (Badge, Banner, LimitState…) : c'est un
/// style, pas une donnée. Elle ne recolore QUE fond+bordure dans le
/// ControlTheme (Resources/Controls/StatCard.axaml) — la maquette source
/// n'impose aucune couleur d'icône par la classe elle-même, l'icône honey de
/// "Paiements en retard" est un style="color:var(--honey-ink)" posé sur
/// l'INSTANCE de l'icône, pas une règle de .stat-card--attention. Ce contrôle
/// reproduit ça en laissant l'icône du gabarit suivre StatCard.Foreground par
/// héritage (défaut InkFaintBrush, design-system.css:360, .stat-card-label
/// .icon) : la vue appelante pose Foreground="{DynamicResource HoneyInkBrush}"
/// sur l'instance de StatCard pour la carte concernée, exactement comme le
/// fait le HTML sur son icône — Valeur/Label/Delta fixent chacun leur propre
/// couleur (voir le gabarit) donc n'héritent jamais de ce Foreground, seule
/// l'icône y est sensible.
/// </summary>
public class StatCard : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<StatCard, string?>(nameof(Label));

    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<StatCard, Geometry?>(nameof(Icon));

    public static readonly StyledProperty<string?> ValeurProperty =
        AvaloniaProperty.Register<StatCard, string?>(nameof(Valeur));

    public static readonly StyledProperty<string?> DeltaProperty =
        AvaloniaProperty.Register<StatCard, string?>(nameof(Delta));

    /// <summary>"up" / "down" / "honey" / "success" / neutre par défaut
    /// (null ou toute autre valeur) — voir le commentaire de tête de la
    /// classe.</summary>
    public static readonly StyledProperty<string?> DeltaVarianteProperty =
        AvaloniaProperty.Register<StatCard, string?>(nameof(DeltaVariante));

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? Valeur
    {
        get => GetValue(ValeurProperty);
        set => SetValue(ValeurProperty, value);
    }

    public string? Delta
    {
        get => GetValue(DeltaProperty);
        set => SetValue(DeltaProperty, value);
    }

    public string? DeltaVariante
    {
        get => GetValue(DeltaVarianteProperty);
        set => SetValue(DeltaVarianteProperty, value);
    }
}
