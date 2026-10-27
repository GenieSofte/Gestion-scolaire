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

    /// <summary>Le code reconnu, sans espaces ni majuscules ; null s'il n'est pas l'une des six teintes.</summary>
    public static string? Reconnaitre(string? couleur)
    {
        var code = couleur?.Trim().ToLowerInvariant();
        return code is not null && Toutes.Contains(code) ? code : null;
    }
}
