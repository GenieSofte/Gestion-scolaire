using System.Globalization;
using System.Text;

namespace GenieSoft.Domain.Regles;

/// <summary>Nettoyage et comparaison de textes saisis (RAPPORT.md §96, Phase 1). Deux libellés « 6ème », « 6EME » et « 6 ème »
/// désignent le même niveau : la comparaison d'unicité se fait sur une CLÉ normalisée (casse, accents, espaces et ponctuation
/// ignorés), jamais sur le texte brut — sinon des doublons passent, surtout lorsque deux postes saisissent hors ligne.</summary>
public static class TexteNormalise
{
    /// <summary>Retire les espaces de bord et réduit toute suite d'espaces (tabulations et sauts de ligne compris) à un seul espace.</summary>
    public static string Nettoyer(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return string.Empty;
        }

        var resultat = new StringBuilder(texte.Length);
        var precedentEstEspace = false;
        foreach (var c in texte.Trim())
        {
            if (char.IsWhiteSpace(c))
            {
                if (!precedentEstEspace)
                {
                    resultat.Append(' ');
                }

                precedentEstEspace = true;
            }
            else
            {
                resultat.Append(c);
                precedentEstEspace = false;
            }
        }

        return resultat.ToString();
    }

    /// <summary>Vrai si le texte (déjà <see cref="Nettoyer"/>é) contient un caractère de contrôle, un caractère invisible de mise
    /// en forme (sens d'écriture, espace de largeur nulle…) ou un chevron « &lt; » / « &gt; » (pas de balisage dans un libellé).</summary>
    public static bool ContientCaracteresInterdits(string texte)
    {
        foreach (var c in texte)
        {
            if (char.IsControl(c) || c is '<' or '>' || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Clé de comparaison : accents retirés, majuscules, uniquement lettres et chiffres.</summary>
    public static string Cle(string? texte)
    {
        var decompose = Nettoyer(texte).Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                resultat.Append(char.ToUpperInvariant(c));
            }
        }

        return resultat.ToString();
    }

    /// <summary>Code technique dérivé d'un libellé : majuscules, accents retirés, tout caractère non alphanumérique remplacé par
    /// « _ » (sans doublon ni « _ » en bout), borné à 50 caractères. Les statuts n'exposent jamais ce code à la saisie : une
    /// divergence entre libellé et code est justement ce qui avait causé un bug réel (RAPPORT.md §39.19).</summary>
    public static string CodeDepuisLibelle(string? libelle)
    {
        var decompose = Nettoyer(libelle).ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder();
        var dernierEstSoulignement = false;
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                resultat.Append(c);
                dernierEstSoulignement = false;
            }
            else if (!dernierEstSoulignement && resultat.Length > 0)
            {
                resultat.Append('_');
                dernierEstSoulignement = true;
            }
        }

        var code = resultat.ToString().TrimEnd('_');
        return code.Length > 50 ? code[..50] : code;
    }
}
