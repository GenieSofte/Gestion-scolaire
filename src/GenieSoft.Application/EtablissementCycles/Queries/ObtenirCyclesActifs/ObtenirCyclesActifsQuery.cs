using MediatR;

namespace GenieSoft.Application.EtablissementCycles.Queries.ObtenirCyclesActifs;

public sealed record ObtenirCyclesActifsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<CycleActifDto>>;
