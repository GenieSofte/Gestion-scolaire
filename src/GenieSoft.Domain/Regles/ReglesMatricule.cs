using System.Globalization;
using System.Text.RegularExpressions;

namespace GenieSoft.Domain.Regles;

/// <summary>Place de l'année scolaire dans un matricule automatique (RAPPORT.md §139).</summary>
public enum AnneeDansMatricule
{
    Aucune = 0,
    DeuxChiffres = 2,
    QuatreChiffres = 4,
}

/// <summary>Modèle d'un matricule automatique : <c>UDO-</c> + <c>2026-</c> (si l'année est retenue) + <c>0042</c>.</summary>
public sealed record FormatMatricule(string? Prefixe, AnneeDansMatricule Annee, int Chiffres, int NumeroDepart, bool RemiseAnnuelle)
{
    public static FormatMatricule ParDefaut { get; } = new(null, AnneeDansMatricule.Aucune, 4, 1, false);
}

/// <summary>
/// Numérotation automatique des matricules (RAPPORT.md §139) : règles pures, les mêmes pour l'écran, le poste hors ligne et le serveur.
/// <list type="bullet">
/// <item>Préfixe libre de 10 caractères au plus (lettres, chiffres, « - » et « / »), mis en majuscules.</item>
/// <item>Compteur de 3 à 6 chiffres, complété par des zéros ; il continue au-delà (10000 après 9999) plutôt que de reboucler.</item>
/// <item>Remise à 1 chaque année : possible seulement si l'année figure dans le matricule, sinon deux élèves auraient le même.</item>
/// <item>Les numéros sont attribués par le serveur, par plages réservées à chaque poste : deux postes hors ligne ne produisent jamais le même.</item>
/// </list>
/// </summary>
public static partial class ReglesMatricule
{
    public const string ChampPrefixe = "Prefixe";
    public const string ChampChiffres = "Chiffres";
    public const string ChampDepart = "Depart";
    public const string ChampRemise = "Remise";

    public const int PrefixeMax = 10;
    public const int ChiffresMin = 3;
    public const int ChiffresMax = 6;
    public const int NumeroDepartMax = 999_999;

    /// <summary>Nombre de numéros réservés à un poste à chaque demande.</summary>
    public const int TaillePlage = 50;

    /// <summary>En dessous de ce nombre de numéros restants, le poste en redemande à la synchronisation suivante.</summary>
    public const int SeuilReapprovisionnement = 10;

    /// <summary>Clé du compteur quand il n'est jamais remis à zéro.</summary>
    public const string CleGlobale = "global";

    [GeneratedRegex("^[A-Z0-9/-]*$")]
    private static partial Regex CaracteresPrefixe();

    /// <summary>Le préfixe tel qu'il sera enregistré : sans espaces autour, en majuscules, null s'il est vide.</summary>
    public static string? NormaliserPrefixe(string? prefixe) =>
        string.IsNullOrWhiteSpace(prefixe) ? null : prefixe.Trim().ToUpperInvariant();

    public static ResultatValidation Valider(FormatMatricule format)
    {
        var resultat = new ResultatValidation();
        var prefixe = NormaliserPrefixe(format.Prefixe);

        if (prefixe is not null && prefixe.Length > PrefixeMax)
            resultat.AjouterErreur(ChampPrefixe, $"Le préfixe ne doit pas dépasser {PrefixeMax} caractères.");
        else if (prefixe is not null && !CaracteresPrefixe().IsMatch(prefixe))
            resultat.AjouterErreur(ChampPrefixe, "Le préfixe ne peut contenir que des lettres sans accent, des chiffres, « - » et « / ».");

        if (format.Chiffres is < ChiffresMin or > ChiffresMax)
            resultat.AjouterErreur(ChampChiffres, $"Le compteur doit avoir entre {ChiffresMin} et {ChiffresMax} chiffres.");

        if (format.NumeroDepart is < 1 or > NumeroDepartMax)
            resultat.AjouterErreur(ChampDepart, "Le premier numéro doit être un nombre entier entre 1 et 999 999.");

        if (format.RemiseAnnuelle && format.Annee == AnneeDansMatricule.Aucune)
            resultat.AjouterErreur(ChampRemise,
                "La remise à 1 chaque année exige que l'année figure dans le matricule : sinon deux élèves auraient le même.");

        if (!Enum.IsDefined(format.Annee))
            resultat.AjouterErreur(ChampRemise, "Choisissez comment l'année figure dans le matricule.");

        return resultat;
    }

    /// <summary>« UDO-2026-0042 » : <paramref name="anneeDebut"/> est l'année où commence l'année scolaire en cours (2026 pour 2026-2027).</summary>
    public static string Formater(FormatMatricule format, int anneeDebut, long numero)
    {
        var annee = format.Annee switch
        {
            AnneeDansMatricule.QuatreChiffres => anneeDebut.ToString("0000", CultureInfo.InvariantCulture) + "-",
            AnneeDansMatricule.DeuxChiffres => (anneeDebut % 100).ToString("00", CultureInfo.InvariantCulture) + "-",
            _ => string.Empty,
        };
        return NormaliserPrefixe(format.Prefixe) + annee + numero.ToString(new string('0', format.Chiffres), CultureInfo.InvariantCulture);
    }

    /// <summary>Compteur auquel appartient un numéro : un par année si le compteur repart à 1 chaque année, un seul sinon.</summary>
    public static string Cle(FormatMatricule format, int anneeDebut) =>
        format.RemiseAnnuelle && format.Annee != AnneeDansMatricule.Aucune
            ? anneeDebut.ToString(CultureInfo.InvariantCulture)
            : CleGlobale;

    /// <summary>Message quand le mode automatique est verrouillé et qu'on tente de revenir à la saisie manuelle.</summary>
    public const string MessageRetourManuelInterdit =
        "La numérotation automatique est définitive : des matricules ont déjà été attribués avec elle. Vous pouvez encore changer son modèle, "
        + "pour les élèves suivants, mais plus revenir à la saisie manuelle.";
}
