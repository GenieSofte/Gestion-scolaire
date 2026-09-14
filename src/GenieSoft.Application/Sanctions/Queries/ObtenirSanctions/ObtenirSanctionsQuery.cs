using MediatR;

namespace GenieSoft.Application.Sanctions.Queries.ObtenirSanctions;

public sealed record ObtenirSanctionsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<SanctionDto>>;
