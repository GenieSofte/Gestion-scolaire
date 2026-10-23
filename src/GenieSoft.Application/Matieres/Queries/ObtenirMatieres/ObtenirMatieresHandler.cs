using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Matieres.Queries.ObtenirMatieres;

public sealed class ObtenirMatieresHandler : IRequestHandler<ObtenirMatieresQuery, IReadOnlyList<MatiereDto>>
{
    private readonly IMatiereRepository _matieres;

    public ObtenirMatieresHandler(IMatiereRepository matieres) => _matieres = matieres;

    public async Task<IReadOnlyList<MatiereDto>> Handle(ObtenirMatieresQuery request, CancellationToken ct)
    {
        var matieres = await _matieres.ObtenirToutesAsync(request.EtablissementId, ct);
        return matieres
            .Select(m => new MatiereDto(m.Id, m.Nom, m.Code, m.EstSupprime, m.OrdreBulletin, m.GroupeBulletin, m.Nature))
            .ToList();
    }
}
