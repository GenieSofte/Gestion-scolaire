using System.Globalization;
using Avalonia;
using Avalonia.Controls;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Colonnes d'un tableau, définies UNE fois (ressource texte) et posées à l'identique sur l'en-tête et sur chaque ligne :
/// <c>controls:ColonnesTableau.Definition="{StaticResource ColonnesPaiements}"</c>. Une largeur fixe par colonne, sauf une
/// élastique écrite « *180 » (étoile, au moins 180) : les cellules restent sous leur titre quelle que soit la longueur du
/// texte. (Des proportions « 2.2*,0.9* » se recalculaient ligne par ligne d'après le contenu dans une zone défilable : RAPPORT.md §157.)
/// </summary>
public static class ColonnesTableau
{
    public static readonly AttachedProperty<string?> DefinitionProperty =
        AvaloniaProperty.RegisterAttached<Grid, string?>("Definition", typeof(ColonnesTableau));

    static ColonnesTableau() =>
        DefinitionProperty.Changed.AddClassHandler<Grid>((grille, e) => Appliquer(grille, e.NewValue as string));

    public static string? GetDefinition(Grid grille) => grille.GetValue(DefinitionProperty);

    public static void SetDefinition(Grid grille, string? valeur) => grille.SetValue(DefinitionProperty, valeur);

    private static void Appliquer(Grid grille, string? definition)
    {
        grille.ColumnDefinitions.Clear();
        if (string.IsNullOrWhiteSpace(definition)) return;
        foreach (var morceau in definition.Split(','))
            grille.ColumnDefinitions.Add(Lire(morceau.Trim()));
    }

    /// <summary>« 120 » fixe, « * » élastique, « *180 » élastique d'au moins 180, « Auto » selon le contenu.</summary>
    public static ColumnDefinition Lire(string morceau)
    {
        if (morceau.StartsWith('*'))
        {
            var colonne = new ColumnDefinition(1, GridUnitType.Star);
            if (morceau.Length > 1) colonne.MinWidth = double.Parse(morceau[1..], CultureInfo.InvariantCulture);
            return colonne;
        }

        return morceau.Equals("Auto", System.StringComparison.OrdinalIgnoreCase)
            ? new ColumnDefinition(GridLength.Auto)
            : new ColumnDefinition(double.Parse(morceau, CultureInfo.InvariantCulture), GridUnitType.Pixel);
    }
}
