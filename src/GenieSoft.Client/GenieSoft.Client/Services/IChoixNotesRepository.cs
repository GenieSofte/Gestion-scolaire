using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Les choix sur les notes, tous tracés (RAPPORT.md §120) : neutraliser une note, annuler une évaluation, et les rétablir. Une note
/// neutralisée ou une évaluation annulée reste visible, mais ne compte plus dans aucune moyenne. « Supprimer une note » n'existe pas : une
/// suppression détruirait la preuve en cas de contestation. Séparée de <see cref="INoteRepository"/> et <see cref="IEvaluationRepository"/> : ces
/// gestes ne se font que sur le poste (SQLite local, synchronisé comme le reste), il n'y a pas d'équivalent HTTP.</summary>
public interface IChoixNotesRepository
{
    /// <summary>La note ne compte plus. <paramref name="motif"/> est le texte enregistré (voir <c>ReglesNote.ComposerMotif</c>). Avant le
    /// verrouillage de l'évaluation, le droit de modifier une note suffit ; ensuite, seule la direction (droit de valider) le peut.</summary>
    Task NeutraliserNoteAsync(Guid noteId, string motif, CancellationToken ct);

    /// <summary>La note compte de nouveau. Mêmes droits que <see cref="NeutraliserNoteAsync"/>.</summary>
    Task RetablirNoteAsync(Guid noteId, CancellationToken ct);

    /// <summary>L'évaluation ne compte plus. La direction le peut à tout moment ; l'enseignant (droit de modifier une évaluation) tant
    /// qu'elle est en brouillon.</summary>
    Task AnnulerEvaluationAsync(Guid evaluationId, string motif, CancellationToken ct);

    /// <summary>L'évaluation compte de nouveau. Mêmes droits que <see cref="AnnulerEvaluationAsync"/>.</summary>
    Task RetablirEvaluationAsync(Guid evaluationId, CancellationToken ct);
}
