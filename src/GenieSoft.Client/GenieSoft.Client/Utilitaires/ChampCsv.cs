namespace GenieSoft.Client.Utilitaires;

/// <summary>Un champ d'export CSV (séparateur « ; »). AUDIT W5 : un texte qui commence par = + - @ tabulation ou retour chariot est lu comme
/// une formule par Excel ou LibreOffice ; il est préfixé d'une apostrophe, qui l'affiche comme du texte.</summary>
public static class ChampCsv
{
    public static string Ecrire(string valeur)
    {
        if (valeur.Length > 0 && valeur[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            valeur = "'" + valeur;

        return valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n') || valeur.Contains('\r')
            ? $"\"{valeur.Replace("\"", "\"\"")}\""
            : valeur;
    }
}
