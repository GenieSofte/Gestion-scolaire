namespace GenieSoft.Application.Matieres.Queries.ObtenirMatieres;

public sealed record MatiereDto(Guid Id, string Nom, string? Code, bool EstSupprime);
