namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;

public sealed record UtilisateurResumeDto(Guid Id, string NomUtilisateur, string NomComplet, bool Actif);
