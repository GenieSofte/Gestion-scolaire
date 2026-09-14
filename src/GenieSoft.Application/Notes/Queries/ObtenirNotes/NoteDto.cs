namespace GenieSoft.Application.Notes.Queries.ObtenirNotes;

public sealed record NoteDto(Guid Id, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);
