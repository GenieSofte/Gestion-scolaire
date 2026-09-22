using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.EtablissementTypesEnseignement.Queries.ObtenirTypesEnseignementActifs;

public sealed class ObtenirTypesEnseignementActifsHandler : IRequestHandler<ObtenirTypesEnseignementActifsQuery, IReadOnlyList<TypeEnseignementActifDto>>
{
    private readonly IEtablissementTypeEnseignementActifRepository _typesActifs;

    public ObtenirTypesEnseignementActifsHandler(IEtablissementTypeEnseignementActifRepository typesActifs) => _typesActifs = typesActifs;

    public async Task<IReadOnlyList<TypeEnseignementActifDto>> Handle(ObtenirTypesEnseignementActifsQuery request, CancellationToken ct)
    {
        var actifs = await _typesActifs.ObtenirTousAsync(request.EtablissementId, ct);
        return actifs
            .Select(a => new TypeEnseignementActifDto(a.Id, a.TypeEnseignement, a.DateActivation))
            .ToList();
    }
}
