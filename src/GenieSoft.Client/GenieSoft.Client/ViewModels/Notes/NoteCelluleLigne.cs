using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>Une cellule du tableau de saisie (une note d'un élève pour une
/// évaluation). <see cref="EstVerrouillee"/> reflète le statut réel de
/// l'évaluation (Validée) — Note.Modifier/CreerNote refusent déjà côté
/// serveur toute écriture sur une évaluation validée ; la cellule est
/// désactivée côté client pour ne jamais proposer une saisie vouée à
/// échouer.</summary>
public partial class NoteCelluleLigne : ObservableObject
{
    public Guid EvaluationId { get; }
    public Guid EleveId { get; }
    public decimal CoefficientEvaluation { get; }
    public decimal NoteMaximaleEvaluation { get; }
    public bool EstVerrouillee { get; }

    [ObservableProperty]
    public partial decimal? Valeur { get; set; }

    [ObservableProperty]
    public partial bool EstAbsent { get; set; }

    /// <summary>Cocher "Absent" efface la valeur saisie — les deux sont
    /// mutuellement exclusifs, même sémantique que Note.Absent côté serveur.</summary>
    partial void OnEstAbsentChanged(bool value)
    {
        if (value) Valeur = null;
    }

    public NoteCelluleLigne(
        Guid evaluationId, Guid eleveId, decimal coefficientEvaluation, decimal noteMaximaleEvaluation,
        bool estVerrouillee, decimal? valeur, bool estAbsent)
    {
        EvaluationId = evaluationId;
        EleveId = eleveId;
        CoefficientEvaluation = coefficientEvaluation;
        NoteMaximaleEvaluation = noteMaximaleEvaluation;
        EstVerrouillee = estVerrouillee;
        Valeur = valeur;
        EstAbsent = estAbsent;
    }
}
