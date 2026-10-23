namespace GenieSoft.Application.Notes.Queries.ObtenirNotes;

/// <summary>Une note. <paramref name="Neutralisee"/> : elle reste visible mais ne compte plus (RAPPORT.md §120), son motif est <paramref name="MotifNeutralisation"/>.</summary>
public sealed record NoteDto(
    Guid Id, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent, bool Neutralisee = false, string? MotifNeutralisation = null);
