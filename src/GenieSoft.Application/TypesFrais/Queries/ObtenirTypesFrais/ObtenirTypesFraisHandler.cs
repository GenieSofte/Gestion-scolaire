using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesFrais.Queries.ObtenirTypesFrais;

public sealed class ObtenirTypesFraisHandler : IRequestHandler<ObtenirTypesFraisQuery, IReadOnlyList<TypeFraisDto>>
{
    private readonly ITypeFraisRepository _typesFrais;

    public ObtenirTypesFraisHandler(ITypeFraisRepository typesFrais) => _typesFrais = typesFrais;

    public async Task<IReadOnlyList<TypeFraisDto>> Handle(ObtenirTypesFraisQuery request, CancellationToken ct)
    {
        var typesFrais = await _typesFrais.ObtenirTousAsync(request.EtablissementId, ct);
        return typesFrais.Select(t => new TypeFraisDto(t.Id, t.Nom, t.Code, t.Obligatoire, t.Recurrent, t.MontantDefaut, t.Systeme, t.EtablissementId, t.EstSupprime)).ToList();
    }
}
