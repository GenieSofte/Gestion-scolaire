namespace GenieSoft.Domain.Regles;

/// <summary>Documents légaux que l'utilisateur accepte dans GénieSchool. Les textes eux-mêmes et leur version en vigueur vivent dans
/// le poste (Assets/Juridique) : le serveur ne connaît que les codes, pour refuser une acceptation d'un document inconnu.</summary>
public static class DocumentsLegaux
{
    /// <summary>Conditions générales d'utilisation : à accepter à la première connexion, puis à chaque nouvelle version.</summary>
    public const string ConditionsUtilisation = "conditions_utilisation";

    public const int LongueurMaxVersion = 20;

    public static bool EstConnu(string? document) => document == ConditionsUtilisation;
}
