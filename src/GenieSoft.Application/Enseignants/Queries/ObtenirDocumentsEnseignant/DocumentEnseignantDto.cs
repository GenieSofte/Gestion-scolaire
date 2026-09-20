namespace GenieSoft.Application.Enseignants.Queries.ObtenirDocumentsEnseignant;

public sealed record DocumentEnseignantDto(Guid Id, string Type, string NomFichier, string TypeContenu, int TailleOctets, DateTime DateCreation);
