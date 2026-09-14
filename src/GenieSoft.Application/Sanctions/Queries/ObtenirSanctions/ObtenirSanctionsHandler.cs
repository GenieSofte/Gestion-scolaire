using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Sanctions.Queries.ObtenirSanctions;

public sealed class ObtenirSanctionsHandler : IRequestHandler<ObtenirSanctionsQuery, IReadOnlyList<SanctionDto>>
{
    private readonly ISanctionRepository _sanctions;

    public ObtenirSanctionsHandler(ISanctionRepository sanctions) => _sanctions = sanctions;

    public async Task<IReadOnlyList<SanctionDto>> Handle(ObtenirSanctionsQuery request, CancellationToken ct)
    {
        var sanctions = await _sanctions.ObtenirTousAsync(request.EtablissementId, ct);
        return sanctions.Select(s => new SanctionDto(
            s.Id, s.IncidentId, s.EleveId, s.TypeSanctionId, s.DateDebut, s.DateFin, s.Statut, s.MotifAnnulation, s.DecidePar, s.ValidePar)).ToList();
    }
}
