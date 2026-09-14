using System.Globalization;
using System.Text;

namespace GenieSoft.IconGen;

/// <summary>
/// Convertit les primitives SVG du fichier PLAN/prototype/icons.svg en données
/// de chemin acceptées par la mini-syntaxe de StreamGeometry d'Avalonia.
/// Toutes les fonctions sont pures : mêmes entrées, même sortie, aucun état.
/// </summary>
public static class SvgVersGeometrie
{
    /// <summary>
    /// Écrit un nombre en culture invariante, sans zéros de queue.
    /// Indispensable : sur une machine en locale française, "9.5" deviendrait
    /// "9,5" et Avalonia ne saurait plus analyser le chemin.
    /// </summary>
    public static string Nombre(double valeur) =>
        valeur.ToString("0.####", CultureInfo.InvariantCulture);

    public static string Ligne(double x1, double y1, double x2, double y2) =>
        $"M{Nombre(x1)},{Nombre(y1)} L{Nombre(x2)},{Nombre(y2)}";

    /// <summary>
    /// Un cercle s'exprime en deux demi-arcs : aucune primitive « cercle »
    /// n'existe dans la syntaxe de chemin.
    /// </summary>
    public static string Cercle(double cx, double cy, double r) =>
        Ellipse(cx, cy, r, r);

    public static string Ellipse(double cx, double cy, double rx, double ry)
    {
        var gauche = Nombre(cx - rx);
        var droite = Nombre(cx + rx);
        var centreY = Nombre(cy);
        var rayons = $"{Nombre(rx)},{Nombre(ry)}";
        return $"M{gauche},{centreY} A{rayons} 0 1 0 {droite},{centreY} " +
               $"A{rayons} 0 1 0 {gauche},{centreY} Z";
    }

    /// <param name="rayon">Valeur de l'attribut rx ; 0 pour un rectangle droit.</param>
    public static string Rectangle(double x, double y, double largeur, double hauteur, double rayon)
    {
        var droite = x + largeur;
        var bas = y + hauteur;

        if (rayon <= 0)
        {
            return $"M{Nombre(x)},{Nombre(y)} H{Nombre(droite)} " +
                   $"V{Nombre(bas)} H{Nombre(x)} Z";
        }

        // Le rayon ne peut pas dépasser la moitié du plus petit côté.
        var r = Math.Min(rayon, Math.Min(largeur, hauteur) / 2);
        var arc = $"A{Nombre(r)},{Nombre(r)} 0 0 1";

        return $"M{Nombre(x + r)},{Nombre(y)} " +
               $"H{Nombre(droite - r)} {arc} {Nombre(droite)},{Nombre(y + r)} " +
               $"V{Nombre(bas - r)} {arc} {Nombre(droite - r)},{Nombre(bas)} " +
               $"H{Nombre(x + r)} {arc} {Nombre(x)},{Nombre(bas - r)} " +
               $"V{Nombre(y + r)} {arc} {Nombre(x + r)},{Nombre(y)} Z";
    }

    /// <summary>
    /// Convertit l'attribut points d'un polyline ou d'un polygon.
    /// SVG accepte indifféremment la virgule et l'espace comme séparateurs.
    /// </summary>
    public static string Points(string points, bool ferme)
    {
        var nombres = points
            .Split([' ', ',', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => double.Parse(t, CultureInfo.InvariantCulture))
            .ToArray();

        if (nombres.Length < 4 || nombres.Length % 2 != 0)
        {
            throw new ArgumentException(
                $"Liste de points invalide : « {points} » donne {nombres.Length} coordonnées.",
                nameof(points));
        }

        var sb = new StringBuilder();
        sb.Append($"M{Nombre(nombres[0])},{Nombre(nombres[1])}");
        for (var i = 2; i < nombres.Length; i += 2)
        {
            sb.Append($" L{Nombre(nombres[i])},{Nombre(nombres[i + 1])}");
        }
        if (ferme) sb.Append(" Z");
        return sb.ToString();
    }
}
