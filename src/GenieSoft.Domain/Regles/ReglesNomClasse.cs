using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Regles;

/// <summary>Un nom de classe est unique dans son année scolaire (RAPPORT.md §237). La comparaison se fait sur une clé qui
/// confond les écritures d'un même niveau : « 3e A », « 3ème A », « 3 ème A », « 3èmeA », « 3° A », « Troisième A » sont la
/// même classe ; « Tle D1 » = « Terminale D1 » ; « 2nde B » = « Seconde B » ; « Grande section A » = « GS A ». « 3e A » et
/// « 3e B », ou « 3e A » et « 4e A », restent deux classes.</summary>
public static class ReglesNomClasse
{
    // Suffixe ordinal juste après le numéro du niveau, du plus long au plus court (« 3ème », « 1ère », « 2nde », « 1er », « 3e »).
    private static readonly Regex Ordinal = new(@"^(\d+) *(IEME|IEM|EME|ERE|NDE|EM|ME|ER|RE|ND|DE|E)", RegexOptions.Compiled);

    private static readonly Regex NiveauEnLettres = new(
        @"^(PREMIERE|SECONDE|DEUXIEME|TROISIEME|QUATRIEME|CINQUIEME|SIXIEME|TERMINALE|TERMINAL|TERM|TALE)", RegexOptions.Compiled);

    private static readonly Regex SectionMaternelle = new(@"^(PETITE|MOYENNE|GRANDE) *SECTION", RegexOptions.Compiled);

    private static readonly Dictionary<string, string> ValeurNiveau = new(StringComparer.Ordinal)
    {
        ["PREMIERE"] = "1", ["SECONDE"] = "2", ["DEUXIEME"] = "2", ["TROISIEME"] = "3", ["QUATRIEME"] = "4",
        ["CINQUIEME"] = "5", ["SIXIEME"] = "6", ["TERMINALE"] = "TLE", ["TERMINAL"] = "TLE", ["TERM"] = "TLE", ["TALE"] = "TLE",
    };

    /// <summary>Clé de comparaison : majuscules sans accents, séparateurs ignorés, suffixe ordinal retiré après le numéro du
    /// niveau, niveau écrit en lettres ramené à son abréviation. Limite connue : « 6 E » (section E sans suffixe) se lit « 6e ».</summary>
    public static string Cle(string? nom)
    {
        // FormKD : « ᵉ » devient « e » ; « º » et « ª » sont des marques d'ordinal comme « ° », donc des séparateurs.
        var texte = new StringBuilder();
        foreach (var c in TexteNormalise.Nettoyer(nom).Replace('º', ' ').Replace('ª', ' ').Normalize(NormalizationForm.FormKD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                texte.Append(char.IsLetterOrDigit(c) ? char.ToUpperInvariant(c) : ' ');
            }
        }

        // Le suffixe ordinal est retiré AVANT de traduire les mots : « Seconde E » ne doit pas perdre sa section E.
        var cle = Ordinal.Replace(texte.ToString().Trim(), "$1");
        cle = SectionMaternelle.Replace(cle, m => m.Groups[1].Value[0] + "S");
        cle = NiveauEnLettres.Replace(cle, m => ValeurNiveau[m.Value]);
        return cle.Replace(" ", string.Empty);
    }

    /// <summary>Même contrôle parmi des classes : seules comptent les classes actives de l'année <paramref name="anneeId"/>, la
    /// classe <paramref name="ignorerId"/> (celle qu'on modifie ou réactive) exclue.</summary>
    public static string? Doublon(string? nom, Guid anneeId, Guid ignorerId, IEnumerable<Classe> classes) =>
        Doublon(nom, classes.Where(c => c.AnneeScolaireId == anneeId && !c.EstSupprime && c.Id != ignorerId).Select(c => c.Nom));

    /// <summary>Message de refus si <paramref name="nom"/> désigne la même classe qu'un des <paramref name="autresNoms"/>, sinon
    /// null. L'appelant ne passe que les classes actives de la même école et de la même année, la classe elle-même exclue.</summary>
    public static string? Doublon(string? nom, IEnumerable<string> autresNoms)
    {
        var cle = Cle(nom);
        if (cle.Length == 0)
        {
            return null;
        }

        var existant = autresNoms.FirstOrDefault(a => Cle(a) == cle);
        if (existant is null)
        {
            return null;
        }

        var propre = TexteNormalise.Nettoyer(nom);
        var existantPropre = TexteNormalise.Nettoyer(existant);
        return TexteNormalise.Cle(propre) == TexteNormalise.Cle(existantPropre)
            ? $"Une classe « {existantPropre} » existe déjà dans cette année scolaire : deux classes ne peuvent pas porter le même nom."
            : $"Une classe « {existantPropre} » existe déjà dans cette année scolaire : « {propre} » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.";
    }
}
