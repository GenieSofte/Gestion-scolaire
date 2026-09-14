namespace GenieSoft.Application.Appareils.Queries.ObtenirAppareils;

public sealed record AppareilDto(Guid Id, string NomAppareil, string TypeAppareil, DateTime? DerniereSync);
