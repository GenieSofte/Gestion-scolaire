using System.Globalization;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Regles;

/// <summary>Ce qu'une note dit d'un élève pour une évaluation : une valeur, une absence, ou rien (RAPPORT.md §109, B6/B7). « Non noté » est EXCLU de la moyenne ; « Absent » compte 0 (règle validée).</summary>
public enum EtatNote
{
    NonNote,
    Note,
    Absent,
}

/// <summary>Actions écrites dans <see cref="Entities.JournalAuditNotes.Action"/> (RAPPORT.md §109, lot 1F). « modification » existait déjà ; les autres complètent l'historique : première saisie, absence, retrait.</summary>
public static class ActionsJournalNotes
{
    public const string Creation = "creation";
    public const string Modification = "modification";
    public const string Absence = "absence";
    public const string Retrait = "retrait";
}

/// <summary>Règles d'une note (RAPPORT.md §109, Phase 1, lot 1D) : fonctions pures, UNE seule source pour l'interface (message sous la cellule), le service local hors ligne et les handlers serveur.
/// Avant, seule l'interface bornait la note à son barème : le serveur ne contrôlait que « ≥ 0 » et « ≤ 999,99 » (150 sur 20 passait), la voie locale ne contrôlait rien, et « Absent » avec une valeur s'enregistrait.</summary>
public static class ReglesNote
{
    public const string ChampValeur = "Valeur";

    /// <summary>Barème quand l'évaluation n'en porte pas (même défaut que le calcul des moyennes).</summary>
    public const decimal BaremeParDefaut = 20m;

    public static EtatNote Etat(decimal? valeur, bool absent) =>
        absent ? EtatNote.Absent : valeur.HasValue ? EtatNote.Note : EtatNote.NonNote;

    /// <summary>Valide une note saisie : entre 0 et le barème, au plus deux décimales, jamais « absent » ET une valeur.</summary>
    public static ResultatValidation Valider(decimal? valeur, bool absent, decimal? noteMaximale)
    {
        var resultat = new ResultatValidation();
        var bareme = noteMaximale ?? BaremeParDefaut;

        if (absent && valeur.HasValue)
        {
            resultat.AjouterErreur(ChampValeur, "Un élève absent ne peut pas avoir de note : choisissez « Noté » ou « Absent », pas les deux.");
        }
        else if (valeur is { } v)
        {
            if (v < 0 || v > bareme)
            {
                resultat.AjouterErreur(ChampValeur, $"La note doit être comprise entre 0 et {FormaterNombre(bareme)}.");
            }
            else if (decimal.Round(v, 2) != v)
            {
                resultat.AjouterErreur(ChampValeur, "La note ne peut avoir que deux décimales au maximum.");
            }
        }

        return resultat;
    }

    /// <summary>Message de refus si l'évaluation est validée (ses notes sont figées), sinon null.</summary>
    public static string? ErreurEvaluationModifiable(StatutEvaluation statut, string nomEvaluation) =>
        statut == StatutEvaluation.Validee ? MessageEvaluationVerrouillee(nomEvaluation) : null;

    public static string MessageEvaluationVerrouillee(string nomEvaluation) =>
        $"L'évaluation « {nomEvaluation} » est verrouillée : ses notes ne peuvent plus être modifiées.";

    /// <summary>L'action à écrire dans le journal des notes pour passer de l'état ancien à l'état nouveau, ou null s'il n'y a RIEN à consigner (aucun changement réel, ou cellule restée vide).
    /// Avant, le serveur écrivait une entrée « modification » pour chaque note du lot, même inchangée.</summary>
    public static string? ActionJournal(bool existait, decimal? ancienneValeur, bool ancienAbsent, decimal? nouvelleValeur, bool nouvelAbsent)
    {
        var avant = existait ? Etat(ancienneValeur, ancienAbsent) : EtatNote.NonNote;
        var apres = Etat(nouvelleValeur, nouvelAbsent);

        if (avant == apres && (apres != EtatNote.Note || ancienneValeur == nouvelleValeur))
        {
            return null;
        }

        return apres switch
        {
            EtatNote.NonNote => ActionsJournalNotes.Retrait,
            EtatNote.Absent => ActionsJournalNotes.Absence,
            _ => avant == EtatNote.NonNote ? ActionsJournalNotes.Creation : ActionsJournalNotes.Modification,
        };
    }

    /// <summary>Un nombre à la française, sans zéro inutile : 20 → « 20 », 12.5 → « 12,5 ». Indépendant de la culture du poste.</summary>
    public static string FormaterNombre(decimal valeur) =>
        valeur.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
}
