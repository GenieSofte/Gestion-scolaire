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

    /// <summary>La note ne compte plus (RAPPORT.md §120). Le motif est dans <c>Motif</c> ; la valeur ne change pas.</summary>
    public const string Neutralisation = "neutralisation";

    /// <summary>La note compte de nouveau.</summary>
    public const string Retablissement = "retablissement";
}

/// <summary>Les motifs proposés pour neutraliser une note (RAPPORT.md §114.6.3). « Autre » demande une précision.</summary>
public static class MotifsNeutralisation
{
    public const string Dispense = "Dispense";
    public const string AbsenceJustifiee = "Absence justifiée";
    public const string Fraude = "Fraude";
    public const string ErreurDeSaisie = "Erreur de saisie";
    public const string Autre = "Autre";

    public static IReadOnlyList<string> Tous { get; } = [Dispense, AbsenceJustifiee, Fraude, ErreurDeSaisie, Autre];
}

/// <summary>Règles d'une note (RAPPORT.md §109, Phase 1, lot 1D) : fonctions pures, UNE seule source pour l'interface (message sous la cellule), le service local hors ligne et les handlers serveur.
/// Avant, seule l'interface bornait la note à son barème : le serveur ne contrôlait que « ≥ 0 » et « ≤ 999,99 » (150 sur 20 passait), la voie locale ne contrôlait rien, et « Absent » avec une valeur s'enregistrait.</summary>
public static class ReglesNote
{
    public const string ChampValeur = "Valeur";

    public const string ChampMotif = "Motif";
    public const string ChampPrecision = "Precision";

    /// <summary>Longueur maximale du motif enregistré (celle de la colonne et du journal des notes).</summary>
    public const int LongueurMotifMax = 250;

    /// <summary>Barème quand l'évaluation n'en porte pas (même défaut que le calcul des moyennes).</summary>
    public const decimal BaremeParDefaut = 20m;

    /// <summary>Valide le motif choisi dans <see cref="MotifsNeutralisation.Tous"/> et sa précision : « Autre » exige une précision, les autres
    /// motifs l'acceptent. Le motif enregistré est <see cref="ComposerMotif"/>.</summary>
    public static ResultatValidation ValiderMotifNeutralisation(string? motif, string? precision)
    {
        var resultat = new ResultatValidation();
        var motifPropre = TexteNormalise.Nettoyer(motif);
        var precisionPropre = TexteNormalise.Nettoyer(precision);

        if (motifPropre.Length == 0 || !MotifsNeutralisation.Tous.Any(m => TexteNormalise.Cle(m) == TexteNormalise.Cle(motifPropre)))
        {
            resultat.AjouterErreur(ChampMotif, "Choisissez le motif de la neutralisation.");
        }
        else if (TexteNormalise.Cle(motifPropre) == TexteNormalise.Cle(MotifsNeutralisation.Autre) && precisionPropre.Length == 0)
        {
            resultat.AjouterErreur(ChampPrecision, "Précisez le motif (ex. « note reportée sur une autre évaluation »).");
        }
        else if (ComposerMotif(motifPropre, precisionPropre).Length > LongueurMotifMax)
        {
            resultat.AjouterErreur(ChampPrecision, $"Le motif ne peut pas dépasser {LongueurMotifMax} caractères.");
        }

        return resultat;
    }

    /// <summary>Le motif tel qu'il est enregistré et affiché : « Fraude », ou « Autre : note reportée… » avec sa précision.</summary>
    public static string ComposerMotif(string? motif, string? precision)
    {
        var motifPropre = TexteNormalise.Nettoyer(motif);
        var precisionPropre = TexteNormalise.Nettoyer(precision);
        return precisionPropre.Length == 0 ? motifPropre : $"{motifPropre} : {precisionPropre}";
    }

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

    /// <summary>Comme <see cref="ErreurEvaluationModifiable(StatutEvaluation, string)"/>, et une évaluation annulée refuse aussi toute saisie (ses notes ne comptent plus).</summary>
    public static string? ErreurEvaluationModifiable(StatutEvaluation statut, string nomEvaluation, bool annulee) =>
        annulee
            ? $"L'évaluation « {nomEvaluation} » est annulée : ses notes ne peuvent plus être modifiées. Rétablissez-la d'abord."
            : ErreurEvaluationModifiable(statut, nomEvaluation);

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
