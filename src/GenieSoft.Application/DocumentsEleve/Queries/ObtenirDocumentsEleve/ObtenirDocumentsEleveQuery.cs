using MediatR;

namespace GenieSoft.Application.DocumentsEleve.Queries.ObtenirDocumentsEleve;

public sealed record ObtenirDocumentsEleveQuery(Guid EtablissementId) : IRequest<IReadOnlyList<DocumentEleveDto>>;
