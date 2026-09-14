namespace GenieSoft.Application.StatutsEnseignants.Queries.ObtenirStatutsEnseignants;

public sealed record StatutEnseignantDto(Guid Id, string Code, string Libelle, bool Systeme);
