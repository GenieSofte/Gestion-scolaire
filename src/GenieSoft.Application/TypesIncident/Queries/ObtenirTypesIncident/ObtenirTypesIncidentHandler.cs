using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.TypesIncident.Queries.ObtenirTypesIncident;

public sealed class ObtenirTypesIncidentHandler : IRequestHandler<ObtenirTypesIncidentQuery, IReadOnlyList<TypeIncidentDto>>
{
    private readonly ITypeIncidentRepository _types;

    public ObtenirTypesIncidentHandler(ITypeIncidentRepository types) => _types = types;

    public async Task<IReadOnlyList<TypeIncidentDto>> Handle(ObtenirTypesIncidentQuery request, CancellationToken ct)
    {
        var types = await _types.ObtenirTousAsync(request.EtablissementId, ct);
        return types.Select(t => new TypeIncidentDto(t.Id, t.Code, t.Libelle, t.Systeme, t.EtablissementId)).ToList();
    }
}
