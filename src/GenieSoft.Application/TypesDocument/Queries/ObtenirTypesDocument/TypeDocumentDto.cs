namespace GenieSoft.Application.TypesDocument.Queries.ObtenirTypesDocument;

public sealed record TypeDocumentDto(Guid Id, string Nom, bool Obligatoire, bool Systeme);
