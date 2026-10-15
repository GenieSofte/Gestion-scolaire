using System.Globalization;
using System.Text;

namespace GenieSoft.Domain.Regles;

/// <summary>Écriture et lecture des montants en francs CFA (RAPPORT.md §100, Phase 1). Le FCFA n'a pas de centimes : un montant s'affiche en entier
/// avec une espace insécable entre les milliers (« 45 000 FCFA »), jamais coupé en fin de ligne.
///
/// La LECTURE est volontairement stricte : un point ou une virgule est REFUSÉ. « 45.000 » (milliers à l'européenne) et « 45.5 » (décimale) ne se
/// distinguent pas sans connaître la culture de l'utilisateur ; en lire un comme l'autre enregistrerait en silence 45 FCFA au lieu de 45 000 —
/// l'erreur la plus coûteuse possible sur un tarif. Mieux vaut redemander une saisie en chiffres.</summary>
public static class MontantsFcfa
{
    private const char EspaceInsecable = ' ';

    /// <summary>« 45 000 » (sans la devise).</summary>
    public static string Nombre(decimal montant) =>
        Math.Round(montant, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture).Replace(',', EspaceInsecable);

    /// <summary>« 45 000 FCFA ».</summary>
    public static string Formater(decimal montant) => $"{Nombre(montant)}{EspaceInsecable}FCFA";

    /// <summary>Lit une saisie de l'utilisateur : des chiffres, avec ou sans espaces entre les milliers, éventuellement suivis de « FCFA » / « F » /
    /// « CFA ». Tout autre signe (point, virgule, lettre, signe moins) donne <see langword="false"/>.</summary>
    public static bool TryAnalyser(string? texte, out decimal montant)
    {
        montant = 0;
        if (string.IsNullOrWhiteSpace(texte))
        {
            return false;
        }

        var propre = texte.Trim();
        foreach (var devise in new[] { "FCFA", "F CFA", "XOF", "CFA", "F" })
        {
            if (propre.EndsWith(devise, StringComparison.OrdinalIgnoreCase))
            {
                propre = propre[..^devise.Length];
                break;
            }
        }

        var chiffres = new StringBuilder();
        foreach (var c in propre)
        {
            if (c is >= '0' and <= '9')
            {
                chiffres.Append(c);
            }
            else if (!(char.IsWhiteSpace(c) || c is '\'' or '’'))
            {
                return false;
            }
        }

        return chiffres.Length is > 0 and <= 12
            && decimal.TryParse(chiffres.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out montant);
    }
}
