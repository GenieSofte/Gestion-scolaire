using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesSanction.Queries.ObtenirTypesSanction;

public sealed class ObtenirTypesSanctionHandler : IRequestHandler<ObtenirTypesSanctionQuery, IReadOnlyList<TypeSanctionDto>>
{
    private readonly ITypeSanctionRepository _types;

    public ObtenirTypesSanctionHandler(ITypeSanctionRepository types) => _types = types;

    public async Task<IReadOnlyList<TypeSanctionDto>> Handle(ObtenirTypesSanctionQuery request, CancellationToken ct)
    {
        var types = await _types.ObtenirTousAsync(request.EtablissementId, ct);
        return types.Select(t => new TypeSanctionDto(t.Id, t.Code, t.Libelle, t.Systeme, t.EtablissementId)).ToList();
    }
}
