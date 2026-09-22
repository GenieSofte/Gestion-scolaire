using System;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une colonne du tableau de saisie — une évaluation réelle
/// (Devoir 1, Composition…) pour la combinaison Classe/Matière/Période
/// sélectionnée. Remplace les 3 colonnes fixes "Devoir 1/Devoir 2/
/// Composition" de la première transcription : le nombre de colonnes suit
/// désormais le nombre réel d'évaluations créées ("Ajouter une évaluation").</summary>
public sealed record EvaluationColonneLigne(Guid Id, string Nom, decimal Coefficient, decimal NoteMaximale, bool EstVerrouillee)
{
    public string CoefficientAffiche => $"coeff. {Coefficient:0.#}";
}
