using MediatR;

namespace GenieSoft.Application.DocumentsGeneres.Queries.ObtenirDocumentsGeneres;

public sealed record ObtenirDocumentsGeneresQuery(Guid EtablissementId, Guid? EleveId) : IRequest<IReadOnlyList<DocumentGenereDto>>;
