using System.Globalization;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Common;

/// <summary>
/// Garde-fous de longueur et de précision partagés par les entités du domaine.
/// SQLite (client) n'impose pas les bornes de colonnes ; seul PostgreSQL (serveur)
/// les fait respecter. Sans ces contrôles, une valeur trop longue ou trop grande
/// saisie hors ligne n'échoue qu'à la synchronisation, avec une erreur SGBD peu
/// claire, au lieu d'échouer immédiatement dans le domaine.
/// </summary>
public static class Garde
{
    /// <summary>
    /// Vérifie qu'une chaîne ne dépasse pas <paramref name="max"/> caractères.
    /// <see langword="null"/> et la chaîne vide sont acceptés : les contrôles
    /// « obligatoire » restent à la charge des entités.
    /// </summary>
    public static void Longueur(string? valeur, int max, string nomChamp)
    {
        if (valeur is { Length: > 0 } && valeur.Length > max)
            throw new DomainException($"{nomChamp} ne peut pas dépasser {max} caractères.");
    }

    /// <summary>Finances, Travail 1c : le franc CFA n'a pas de centimes ; un montant à virgule est une erreur de saisie.</summary>
    public static void FcfaEntier(decimal valeur)
    {
        if (valeur != decimal.Truncate(valeur))
            throw new DomainException("Saisissez un montant en FCFA, sans centimes.");
    }

    /// <summary>
    /// Vérifie qu'un montant reste dans les bornes d'une colonne <c>decimal(precision, echelle)</c>,
    /// soit <c>[-(10^(precision-echelle) - 10^-echelle), 10^(precision-echelle) - 10^-echelle]</c>.
    /// </summary>
    public static void Montant(decimal valeur, int precision, int echelle, string nomChamp)
    {
        if (precision <= 0)
            throw new ArgumentOutOfRangeException(nameof(precision), "La précision doit être strictement positive.");
        if (echelle < 0 || echelle > precision)
            throw new ArgumentOutOfRangeException(nameof(echelle), "L'échelle doit être comprise entre 0 et la précision.");

        var chiffresPartieEntiere = new string('9', precision - echelle);
        var chiffresPartieDecimale = new string('9', echelle);
        var texteMaximum = chiffresPartieEntiere.Length == 0
            ? "0"
            : chiffresPartieEntiere;
        if (echelle > 0)
            texteMaximum += "." + chiffresPartieDecimale;

        var maximum = decimal.Parse(texteMaximum, NumberStyles.Number, CultureInfo.InvariantCulture);

        if (Math.Abs(valeur) > maximum)
        {
            var partieEntiereAffichee = GrouperMilliers(chiffresPartieEntiere.Length == 0 ? "0" : chiffresPartieEntiere);
            var texteAffiche = echelle > 0 ? $"{partieEntiereAffichee},{chiffresPartieDecimale}" : partieEntiereAffichee;
            throw new DomainException($"{nomChamp} ne peut pas dépasser {texteAffiche}.");
        }
    }

    private static string GrouperMilliers(string chiffres)
    {
        var groupes = new List<string>();
        for (var fin = chiffres.Length; fin > 0; fin -= 3)
        {
            var debut = Math.Max(0, fin - 3);
            groupes.Insert(0, chiffres[debut..fin]);
        }

        return string.Join(" ", groupes);
    }
}
