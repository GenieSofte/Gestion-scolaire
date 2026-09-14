namespace GenieSoft.Application.PeriodesNotation.Queries.ObtenirPeriodesNotation;

public sealed record PeriodeNotationDto(Guid Id, Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin, bool Cloturee, bool EnCours);
