using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace GenieSoft.Client.Converters;

/// <summary>Résout une clé de ressource en pinceau — usage strictement réservé
/// à la galerie de tokens, qui est le seul écran à parcourir des noms de
/// ressources en données. Aucun écran métier ne doit faire ça.
///
/// Utilise TryGetResource(cle, ActualThemeVariant, ...) et non TryFindResource
/// (sans variante) : ce dernier échoue silencieusement sur les ressources
/// posées dans ResourceDictionary.ThemeDictionaries quand il est appelé sur
/// l'Application elle-même hors d'un parcours d'arbre visuel — même constat
/// que celui déjà documenté dans ThemeTests.CouleurDe.</summary>
public sealed class RessourceEnPinceau : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string cle
            && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v)
            ? v
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RessourceEnGeometrie : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string cle
            && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v)
            ? v as Geometry
            : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Résout une clé de ressource (x:Double) en GridLength — sert
/// ColumnDefinition.Width (tâche « coquille + primitives », P2a,
/// AppShell : la colonne de sidebar vaut SidebarW, Dimensions.axaml).
/// ColumnDefinition.Width est de type GridLength, pas double : assigner
/// directement une ressource x:Double lève une InvalidCastException à
/// l'exécution (Avalonia ne convertit jamais implicitement un double en
/// GridLength pour une valeur de Binding/DynamicResource, même piège de
/// type que Thickness ailleurs dans ce fichier — AVLN3000 n'est que
/// l'erreur de COMPILATION XAML de ce même problème ; ici la propriété
/// cible n'est pas un champ de x:Arguments mais bien une AvaloniaProperty
/// de type GridLength, donc l'échec serait silencieux/à l'exécution plutôt
/// qu'un refus de compiler, d'où ce converter dédié plutôt qu'une
/// affectation directe.</summary>
public sealed class RessourceEnGridLength : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => parameter is string cle && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d
            ? new GridLength(d)
            : GridLength.Auto;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RessourceEnLargeur : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string cle
            && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v)
            && v is double d
            ? d
            : 0d;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit un Padding symétrique horizontal/vertical à partir de
/// deux clés de ressource ("horizontale,verticale" en ConverterParameter).
/// Sert .skip-link (design-system.css:46 : padding: space-2 space-4).
///
/// Existe parce que Avalonia refuse un DynamicResource par champ dans un
/// x:Arguments de Thickness (erreur de compilation AVLN3000 : « value types
/// can only be loaded via converters ») — la valeur ne peut être assemblée
/// qu'en code, jamais en XAML pur, dès qu'elle mélange plusieurs ressources.
/// La valeur ignorée en entrée (RelativeSource Self) ne sert qu'à donner un
/// Binding valide au Setter ; seul ConverterParameter est lu.
///
/// Lit via TryGetResource(cle, ActualThemeVariant, ...), pas TryFindResource :
/// Space2/Space4 sont des ressources globales (Dimensions.axaml, une
/// MergedDictionary, jamais un ThemeDictionary) donc TryFindResource
/// fonctionnerait ici aussi, mais TryGetResource est la convention déjà
/// suivie par RessourceEnPinceau/RessourceEnGeometrie/RessourceEnLargeur
/// ci-dessus pour toute lecture de ressource par nom dans ce fichier —
/// aucune raison d'introduire une deuxième façon de faire la même chose.</summary>
public sealed class RessourcesEnEpaisseurHorizontaleVerticale : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var cles = (parameter as string)?.Split(',') ?? Array.Empty<string>();
        if (cles.Length != 2) return new Thickness(0);

        var horizontale = LireDouble(cles[0]);
        var verticale = LireDouble(cles[1]);
        return new Thickness(horizontale, verticale, horizontale, verticale);
    }

    private static double LireDouble(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d ? d : 0d;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit une marge posée sur le seul côté haut, à partir d'une
/// clé de ressource passée en ConverterParameter ; les trois autres côtés
/// valent 0 (l'absence de marge, pas une valeur du design system). Sert
/// .role-grid (design-system.css:299 : margin-top: space-2) — même raison
/// d'être que RessourcesEnEpaisseurHorizontaleVerticale ci-dessus : Avalonia
/// n'accepte pas de DynamicResource par champ de Thickness en XAML pur.
/// Même choix de TryGetResource plutôt que TryFindResource, pour la même
/// raison de convention (voir le commentaire de
/// RessourcesEnEpaisseurHorizontaleVerticale ci-dessus).</summary>
public sealed class RessourceEnMargeHaute : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => parameter is string cle && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d
            ? new Thickness(0, d, 0, 0)
            : new Thickness(0);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit une marge posée sur le seul côté bas, à partir d'une
/// clé de ressource passée en ConverterParameter ; les trois autres côtés
/// valent 0 (l'absence de marge, pas une valeur du design system). Symétrique
/// de RessourceEnMargeHaute ci-dessus, côté bas plutôt que haut. Sert
/// PageHeader (tâche 9, design-system.css:195-198 : .page-header, margin-
/// bottom: space-6), Breadcrumb (design-system.css:203 : .breadcrumb, margin-
/// bottom: space-2) et Skeleton.line-name (design-system.css:633 :
/// .skeleton-line--name, margin-bottom: space-1) — trois consommateurs déjà
/// identifiés, d'où ce converter plutôt qu'un Setter de Margin dupliqué trois
/// fois avec un Thickness codé en dur par appelant. Même contournement
/// AVLN3000, même choix de TryGetResource, mêmes raisons que
/// RessourceEnMargeHaute ci-dessus.</summary>
public sealed class RessourceEnMargeBasse : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => parameter is string cle && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d
            ? new Thickness(0, 0, 0, d)
            : new Thickness(0);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit un padding horizontal symétrique (gauche = droite), à
/// partir d'une clé de ressource passée en ConverterParameter ; la
/// composante verticale vaut toujours 0 (l'absence de padding vertical, pas
/// une valeur du design system — même logique que le 0 fixe de
/// RessourceEnMargeHaute ci-dessus, côté horizontal cette fois). Sert Button
/// (design-system.css:212 et :243 : padding: 0 space-4 en taille de base,
/// 0 space-3 en .btn--sm) — trouvé pour la tâche 3 comme réponse à son
/// point de vérification 2 : garder Padding="16,0" en dur aurait recopié un
/// nombre sans lien visible avec Space4/Space3, alors que ce converter
/// dérive réellement 16/12 de la ressource au lieu de le deviner. Même
/// contournement que RessourcesEnEpaisseurHorizontaleVerticale/
/// RessourceEnMargeHaute : Avalonia refuse un DynamicResource par champ de
/// Thickness en XAML pur (AVLN3000), l'assemblage ne peut se faire qu'en
/// code dès qu'il mélange une ressource et une constante. Même choix de
/// TryGetResource, pour la même raison de convention que les converters
/// ci-dessus.</summary>
public sealed class RessourceEnPaddingHorizontal : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => parameter is string cle && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d
            ? new Thickness(d, 0, d, 0)
            : new Thickness(0);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit un padding dont la composante horizontale vient d'une
/// ressource et la composante verticale est un littéral fixe non tokenisé, à
/// partir de "cléRessourceHorizontale,verticaleLittérale" en
/// ConverterParameter. Sert Badge (tâche 6, design-system.css:331 :
/// padding: 2px var(--space-2)) : les 2px verticaux sont écrits en dur dans
/// le CSS (ce n'est pas un jeton), alors que l'horizontal vient bien de
/// --space-2. Distinct de RessourceEnPaddingHorizontal ci-dessus, qui pose
/// TOUJOURS 0 en vertical (l'absence de padding) : ici la composante
/// verticale n'est pas nulle, c'est une valeur écrite en dur qu'aucune
/// ressource ne porte — le même besoin que RessourceEnMargeHaute, mais côté
/// padding et avec, en plus, une composante horizontale non nulle dérivée
/// d'une ressource. Même contournement AVLN3000 (Avalonia refuse un
/// DynamicResource par champ de Thickness en XAML pur), même choix de
/// TryGetResource pour la lecture par nom, par convention avec les
/// converters ci-dessus.</summary>
public sealed class RessourceEnPaddingHorizontalVerticalFixe : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parties = (parameter as string)?.Split(',') ?? Array.Empty<string>();
        if (parties.Length != 2) return new Thickness(0);

        var horizontale = Application.Current!.TryGetResource(parties[0], Application.Current.ActualThemeVariant, out var v) && v is double d ? d : 0d;
        var verticale = double.Parse(parties[1], CultureInfo.InvariantCulture);
        return new Thickness(horizontale, verticale, horizontale, verticale);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Convertit StatCard.DeltaVariante ("up"/"down"/tout le reste) en
/// pinceau de texte pour la ligne delta (design-system.css:358-359,
/// .stat-card-delta.is-up/.is-down) : "up" -> Sage600Brush, "down" ->
/// DangerBrush, "honey" -> HoneyInkBrush, "success" -> SuccessBrush, neutre
/// (null ou toute autre valeur, ex. "1 238 sur 1 284 élèves" qui ne porte ni
/// is-up ni is-down) -> InkMutedBrush, la couleur de base de .stat-card-delta
/// en l'absence des quatre variantes reconnues. Sert Resources/Controls/
/// StatCard.axaml — voir Controls/StatCard.cs pour la justification de
/// DeltaVariante en StyledProperty plutôt qu'en Classes.</summary>
public sealed class DeltaVarianteEnPinceau : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var cle = (value as string) switch
        {
            "up" => "Sage600Brush",
            "down" => "DangerBrush",
            "honey" => "HoneyInkBrush",
            "success" => "SuccessBrush",
            _ => "InkMutedBrush",
        };
        return Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) ? v : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit une marge symétrique posée sur les deux côtés verticaux
/// (haut = bas), à partir d'une clé de ressource passée en ConverterParameter ;
/// les deux côtés horizontaux valent toujours 0 (l'absence de marge, pas une
/// valeur du design system). Sert Border.dropdown-sep (tâche « coquille +
/// primitives », P2a, design-system.css:570 : .dropdown-sep, margin: space-2
/// 0) — aucun des converters ci-dessus ne pose une marge symétrique sur les
/// deux côtés verticaux à la fois (RessourceEnMargeHaute/RessourceEnMargeBasse
/// ne posent qu'un seul côté chacun). Symétrique de RessourceEnPaddingHorizontal
/// (même fichier, plus haut), côté marge et côté vertical plutôt
/// qu'horizontal. Même contournement AVLN3000, même choix de TryGetResource,
/// pour les mêmes raisons de convention que les converters ci-dessus.</summary>
public sealed class RessourceEnMargeVerticale : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => parameter is string cle && Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d
            ? new Thickness(0, d, 0, d)
            : new Thickness(0);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit une marge dont les deux côtés horizontaux (gauche =
/// droite) viennent d'une première clé de ressource, et dont seul le bas
/// vient d'une seconde ; le haut vaut toujours 0. Deux clés en
/// ConverterParameter ("horizontale,basse"). Sert Button.sidebar-search
/// (tâche « coquille + primitives », P2a, design-system.css:108 : .sidebar-
/// search, margin: 0 space-3 space-3 — raccourci CSS à 3 valeurs :
/// haut=0, gauche=droite=space-3, bas=space-3) : aucun converter ci-dessus
/// ne pose 0 en haut ET une valeur en bas à la fois (RessourceEnMargeBasse
/// pose aussi 0 des deux côtés horizontaux). Même contournement AVLN3000,
/// même choix de TryGetResource, mêmes raisons de convention que les
/// converters ci-dessus.</summary>
public sealed class RessourcesEnMargeHorizontaleEtBasse : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var cles = (parameter as string)?.Split(',') ?? Array.Empty<string>();
        if (cles.Length != 2) return new Thickness(0);

        var horizontale = LireDouble(cles[0]);
        var basse = LireDouble(cles[1]);
        return new Thickness(horizontale, 0, horizontale, basse);
    }

    private static double LireDouble(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d ? d : 0d;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit un padding dont les deux côtés horizontaux (gauche =
/// droite) viennent d'une première clé de ressource, le haut d'une seconde et
/// le bas d'une troisième — trois clés en ConverterParameter
/// ("horizontale,haute,basse"). Sert AppShell (tâche « coquille +
/// primitives », P2a, design-system.css:93 : .sidebar-brand, padding:
/// space-6 space-4 space-4 — raccourci CSS à 3 valeurs : haut=space-6,
/// gauche=droite=space-4, bas=space-4) : aucun converter ci-dessus ne pose
/// trois valeurs indépendantes (les deux côtés horizontaux, seuls,
/// combinés symétriques). Distinct de RessourcesEnEpaisseurHorizontaleVerticale
/// (une seule valeur verticale, appliquée identique en haut ET en bas).
/// Même contournement AVLN3000, même choix de TryGetResource, mêmes
/// raisons de convention que les converters ci-dessus.</summary>
public sealed class RessourcesEnPaddingHorizontalHautBas : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var cles = (parameter as string)?.Split(',') ?? Array.Empty<string>();
        if (cles.Length != 3) return new Thickness(0);

        var horizontale = LireDouble(cles[0]);
        var haute = LireDouble(cles[1]);
        var basse = LireDouble(cles[2]);
        return new Thickness(horizontale, haute, horizontale, basse);
    }

    private static double LireDouble(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d ? d : 0d;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Construit un padding horizontal asymétrique (gauche ≠ droite), à
/// partir de deux clés de ressource ("gauche,droite" en ConverterParameter) ;
/// la composante verticale vaut toujours 0. Sert ComboBox (tâche 4,
/// design-system.css:292 : .select { padding-right: space-8 }, alors que le
/// côté gauche reste space-3 comme .input) — le chevron a besoin de plus de
/// place à droite qu'à gauche, ce qu'aucun des trois converters ci-dessus ne
/// couvre (ils ne posent qu'une seule valeur horizontale symétrique). Même
/// contournement que RessourceEnPaddingHorizontal ci-dessus : Avalonia refuse
/// un DynamicResource par champ de Thickness en XAML pur (AVLN3000). Même
/// choix de TryGetResource, pour la même raison de convention.</summary>
public sealed class RessourcesEnPaddingGaucheDroite : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var cles = (parameter as string)?.Split(',') ?? Array.Empty<string>();
        if (cles.Length != 2) return new Thickness(0);

        var gauche = LireDouble(cles[0]);
        var droite = LireDouble(cles[1]);
        return new Thickness(gauche, 0, droite, 0);
    }

    private static double LireDouble(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is double d ? d : 0d;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
