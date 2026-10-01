namespace GenieSoft.Application.StatutsEleves.Queries.ObtenirStatutsEleves;

public sealed record StatutEleveDto(Guid Id, string Code, string Libelle, bool Systeme, bool CompteCommeActif);
