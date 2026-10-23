using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.GabaritsBulletin.Queries.ObtenirGabaritsBulletin;

public sealed class ObtenirGabaritsBulletinHandler : IRequestHandler<ObtenirGabaritsBulletinQuery, IReadOnlyList<GabaritBulletinDto>>
{
    private readonly IGabaritBulletinRepository _gabarits;

    public ObtenirGabaritsBulletinHandler(IGabaritBulletinRepository gabarits) => _gabarits = gabarits;

    public async Task<IReadOnlyList<GabaritBulletinDto>> Handle(ObtenirGabaritsBulletinQuery request, CancellationToken ct)
    {
        var gabarits = await _gabarits.ObtenirTousAsync(request.EtablissementId, ct);
        return gabarits.Select(g => new GabaritBulletinDto(
            g.Id, g.Nom, g.EnteteHtml, g.PiedPageHtml, g.ConfigurationMisePage, g.ParDefaut, g.Systeme, g.EtablissementId, g.ValidationAvantPublication,
            g.Definition, g.Version, g.Famille, g.Archive))
            .ToList();
    }
}
