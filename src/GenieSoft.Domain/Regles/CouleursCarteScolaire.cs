using System;
using System.Linq;
namespace GenieSoft.Domain.Regles;

/// <summary>Les six teintes d'accent de la carte scolaire (RAPPORT.md §127.6-B) : leur contraste avec le blanc a été vérifié. Pas de nuancier
/// libre, qui produirait des cartes illisibles. Le code est rangé dans l'établissement ; la valeur de la couleur est l'affaire de l'affichage.</summary>
public static class CouleursCarteScolaire
{
    public const string Vert = "vert";
    public const string BleuNuit = "bleu-nuit";
    public const string Bordeaux = "bordeaux";
    public const string Terre = "terre";
    public const string Ardoise = "ardoise";
    public const string Indigo = "indigo";

    public const string ParDefaut = Vert;
    public const int LongueurMax = 20;

    public static readonly IReadOnlyList<string> Toutes = [Vert, BleuNuit, Bordeaux, Terre, Ardoise, Indigo];

    public const string MessageInvalide =
        "La couleur de la carte doit être une des teintes proposées ou un code couleur à 6 chiffres, par exemple #1F4D3A.";

    /// <summary>Le code reconnu : une des six teintes (sans espaces ni majuscules), ou une couleur libre « #RRGGBB » (majuscules, « # » ajouté,
    /// « #RGB » développé) ; null pour tout autre texte.</summary>
    public static string? Reconnaitre(string? couleur)
    {
        var code = couleur?.Trim().ToLowerInvariant();
        if (code is null) return null;
        if (Toutes.Contains(code)) return code;

        var hex = code.TrimStart('#');
        if (hex.Length == 3) hex = string.Concat(hex.Select(c => $"{c}{c}"));
        return hex.Length == 6 && hex.All(Uri.IsHexDigit) ? "#" + hex.ToUpperInvariant() : null;
    }
}
