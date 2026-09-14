namespace GenieSoft.Application.Eleves.Queries.ObtenirEleves;

public sealed record EleveDto(Guid Id, string NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif);
