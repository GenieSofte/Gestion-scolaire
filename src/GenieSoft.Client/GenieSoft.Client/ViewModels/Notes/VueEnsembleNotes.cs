using System;
using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une cellule de la vue d'ensemble de la matière (lecture seule) : « 14,5 », « Abs. » ou « — ». <paramref name="NeComptePas"/> : la note est
/// neutralisée ou son évaluation annulée (RAPPORT.md §120) ; elle reste visible, barrée.</summary>
public sealed record CelluleLecture(string Texte, bool EstAbsent, bool EstVide, bool NeComptePas = false);

/// <summary>Une ligne de la vue d'ensemble de la matière (RAPPORT.md §110, lot 1B) : l'élève, ses notes dans chaque évaluation, sa <b>moyenne provisoire</b> (toutes les évaluations, brouillons compris) et sa
/// <b>moyenne officielle</b> (évaluations verrouillées seulement : c'est celle du bulletin). Avant, une seule colonne « Moyenne » mélangeait les deux et ne correspondait au bulletin qu'une fois tout verrouillé.</summary>
public sealed record LigneVueEnsemble(
    Guid EleveId, string Nom, string Initiales, string Matricule, IReadOnlyList<CelluleLecture> Cellules, string MoyenneProvisoire, string MoyenneOfficielle);

/// <summary>Contexte retenu pendant la session (RAPPORT.md §110, lot 1A) : l'écran est recréé à chaque navigation, et l'enseignant revenait à « Sélectionnez une classe… » à chaque fois. Le dernier choix
/// (classe, matière, période, évaluation) est rappelé, pour le MÊME utilisateur seulement : un autre compte repart d'une page propre.</summary>
public static class ContexteSaisieNotes
{
    public sealed record Choix(Guid UtilisateurId, Guid? ClasseId, Guid? MatiereId, Guid? PeriodeId, Guid? EvaluationId);

    public static Choix? Dernier { get; private set; }

    public static void Memoriser(Guid utilisateurId, Guid? classeId, Guid? matiereId, Guid? periodeId, Guid? evaluationId) =>
        Dernier = new Choix(utilisateurId, classeId, matiereId, periodeId, evaluationId);

    public static void Reinitialiser() => Dernier = null;
}

/// <summary>Ligne de synthèse sous la vue d'ensemble (Travail 21c), une par évaluation : moyenne, plus forte, plus faible (sur le barème de l'évaluation)
/// et part des notes ≥ 10/20. Les absents comptent 0, les cellules vides et les notes qui ne comptent pas sont exclues.</summary>
public sealed record StatistiqueEvaluation(string Moyenne, string PlusForte, string PlusFaible, string Reussite);

/// <summary>Une note dans « Comment cette moyenne est calculée » (Travail 21b) : « Devoir 1 — 15/20 × 2 ».</summary>
public sealed record NoteDetailAffichee(string Libelle, string Valeur, string Poids);

/// <summary>Une composante dans « Comment cette moyenne est calculée » : son nom, son poids, sa moyenne, ses notes. Tout vient du moteur, rien n'est recalculé ici.</summary>
public sealed record ComposanteDetailAffichee(string Libelle, string Poids, string Moyenne, bool Retenue, IReadOnlyList<NoteDetailAffichee> Notes);
