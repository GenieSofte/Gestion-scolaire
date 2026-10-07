using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Queries.ObtenirPeriodesFrais;

public sealed class ObtenirPeriodesFraisHandler : IRequestHandler<ObtenirPeriodesFraisQuery, IReadOnlyList<PeriodeFraisDto>>
{
    private readonly IPeriodeFraisRepository _periodesFrais;

    public ObtenirPeriodesFraisHandler(IPeriodeFraisRepository periodesFrais) => _periodesFrais = periodesFrais;

    public async Task<IReadOnlyList<PeriodeFraisDto>> Handle(ObtenirPeriodesFraisQuery request, CancellationToken ct)
    {
        var periodesFrais = await _periodesFrais.ObtenirTousAsync(request.EtablissementId, ct);
        return periodesFrais.Select(p => new PeriodeFraisDto(p.Id, p.Code, p.Libelle, p.Systeme, p.EtablissementId, p.EstSupprime)).ToList();
    }
}
