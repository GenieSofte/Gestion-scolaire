namespace GenieSoft.Application.DocumentsGeneres.Queries.ObtenirDocumentsGeneres;

public sealed record DocumentGenereDto(Guid Id, Guid EleveId, string TypeDocument, string? CheminFichier, DateTime GenereLe, Guid? GenerePar);
