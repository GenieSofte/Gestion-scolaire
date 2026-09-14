using MediatR;

namespace GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;

public sealed record ObtenirEcheanciersQuery(Guid EtablissementId) : IRequest<IReadOnlyList<EcheancierDto>>;
