using MediatR;

namespace GenieSoft.Application.Inscriptions.Queries.ObtenirInscriptions;

public sealed record ObtenirInscriptionsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<InscriptionDto>>;
