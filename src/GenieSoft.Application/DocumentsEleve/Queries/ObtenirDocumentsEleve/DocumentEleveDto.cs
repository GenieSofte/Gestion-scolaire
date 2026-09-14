namespace GenieSoft.Application.DocumentsEleve.Queries.ObtenirDocumentsEleve;

public sealed record DocumentEleveDto(Guid Id, Guid EleveId, Guid TypeDocumentId, bool Fourni, string? CheminFichier);
