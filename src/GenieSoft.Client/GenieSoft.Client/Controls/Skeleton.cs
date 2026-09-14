using Avalonia.Controls.Primitives;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Rectangle de chargement (design-system.css:602-603) qui pulse en
/// opacité — jamais en dégradé qui glisse, interdit explicitement par le
/// spec car non portable en Avalonia. Aucune propriété propre : ses
/// dimensions sont posées par classe (avatar, line, line-name, line-sub,
/// line-sm, line-md, pill — design-system.css:631-637), même convention que
/// les variantes de Badge/Chip.
/// </summary>
public class Skeleton : TemplatedControl
{
}
