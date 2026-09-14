using MediatR;

namespace GenieSoft.Application.TypesDocument.Queries.ObtenirTypesDocument;

public sealed record ObtenirTypesDocumentQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<TypeDocumentDto>>;
