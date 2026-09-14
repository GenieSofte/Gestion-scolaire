using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.EtablissementCycles.Queries.ObtenirCyclesActifs;

public sealed class ObtenirCyclesActifsHandler : IRequestHandler<ObtenirCyclesActifsQuery, IReadOnlyList<CycleActifDto>>
{
    private readonly IEtablissementCycleActifRepository _cyclesActifs;

    public ObtenirCyclesActifsHandler(IEtablissementCycleActifRepository cyclesActifs) => _cyclesActifs = cyclesActifs;

    public async Task<IReadOnlyList<CycleActifDto>> Handle(ObtenirCyclesActifsQuery request, CancellationToken ct)
    {
        var actifs = await _cyclesActifs.ObtenirTousAsync(request.EtablissementId, ct);
        return actifs
            .Select(a => new CycleActifDto(a.Id, a.Cycle, a.DateActivation))
            .ToList();
    }
}
