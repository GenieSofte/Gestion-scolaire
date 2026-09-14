namespace GenieSoft.Application.BaremesNotation.Queries.ObtenirBaremesNotation;

public sealed record BaremeNotationDto(Guid Id, decimal NoteMaximale, string? RegleArrondi, bool Systeme);
