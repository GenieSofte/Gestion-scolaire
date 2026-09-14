using MediatR;

namespace GenieSoft.Application.Paiements.Queries.ObtenirPaiements;

public sealed record ObtenirPaiementsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<PaiementDto>>;
