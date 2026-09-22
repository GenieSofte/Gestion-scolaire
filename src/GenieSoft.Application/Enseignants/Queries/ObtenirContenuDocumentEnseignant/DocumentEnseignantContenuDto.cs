namespace GenieSoft.Application.Enseignants.Queries.ObtenirContenuDocumentEnseignant;

public sealed record DocumentEnseignantContenuDto(string NomFichier, string TypeContenu, byte[] Contenu);
