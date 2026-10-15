namespace GenieSoft.Domain.Regles;

/// <summary>Contrôle commun du libellé d'un type de frais ou d'une période de frais (RAPPORT.md §100, Phase 1) : longueur, caractères
/// autorisés, au moins une lettre ou un chiffre. Retourne le PREMIER défaut rencontré, déjà rédigé pour l'utilisateur, ou null.
/// Les signes admis (- ' ’ &amp; . , ( ) /) couvrent des noms réels (« Frais d'examen », « Cantine (midi) », « Assurance &amp; santé »).</summary>
internal static class ReglesLibelleFrais
{
    private const string SignesAutorises = "-'’&.,()/";

    /// <param name="propre">Libellé déjà passé par <see cref="TexteNormalise.Nettoyer"/>.</param>
    /// <param name="sujet">« Le nom du type de frais » ou « Le nom de la période » (début de phrase).</param>
    /// <param name="exemple">Exemple affiché quand le libellé est vide.</param>
    public static string? Verifier(string propre, int longueurMin, int longueurMax, string sujet, string exemple)
    {
        if (propre.Length == 0)
        {
            return $"{sujet} est obligatoire (ex. « {exemple} »).";
        }

        if (propre.Length < longueurMin)
        {
            return $"{sujet} doit comporter au moins {longueurMin} caractères.";
        }

        if (propre.Length > longueurMax)
        {
            return $"{sujet} ne doit pas dépasser {longueurMax} caractères.";
        }

        foreach (var c in propre)
        {
            if (!(char.IsLetterOrDigit(c) || c == ' ' || SignesAutorises.Contains(c)))
            {
                return $"{sujet} contient des caractères non autorisés. Utilisez des lettres, des chiffres, des espaces et les signes - ' & . , ( ) /.";
            }
        }

        if (TexteNormalise.Cle(propre).Length == 0)
        {
            return $"{sujet} doit contenir au moins une lettre ou un chiffre.";
        }

        return null;
    }
}
