using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

public sealed record NoteApiDto(Guid Id, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
public sealed record CreerNoteApiRequest(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
public sealed record ModifierNoteApiRequest(decimal? NouvelleValeur, bool Absent, string? Motif);

/// <summary>Abstraction des opérations sur les notes. ObtenirNotesAsync retourne toutes les notes de l'établissement — le filtrage par évaluation se fait côté appelant.</summary>
public interface INoteRepository
{
    Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct);
    Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct);
    Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct);
}
