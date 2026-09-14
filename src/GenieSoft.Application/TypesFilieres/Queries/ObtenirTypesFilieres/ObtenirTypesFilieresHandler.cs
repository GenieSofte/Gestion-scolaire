using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesFilieres.Queries.ObtenirTypesFilieres;

public sealed class ObtenirTypesFilieresHandler : IRequestHandler<ObtenirTypesFilieresQuery, IReadOnlyList<TypeFiliereDto>>
{
    private readonly ITypeFiliereRepository _typesFilieres;

    public ObtenirTypesFilieresHandler(ITypeFiliereRepository typesFilieres) => _typesFilieres = typesFilieres;

    public async Task<IReadOnlyList<TypeFiliereDto>> Handle(ObtenirTypesFilieresQuery request, CancellationToken ct)
    {
        var typesFilieres = await _typesFilieres.ObtenirTousAsync(request.EtablissementId, ct);
        return typesFilieres
            .Select(t => new TypeFiliereDto(t.Id, t.Code, t.Nom, t.Systeme))
            .ToList();
    }
}
