using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.StatutsEleves.Queries.ObtenirStatutsEleves;

public sealed class ObtenirStatutsElevesHandler : IRequestHandler<ObtenirStatutsElevesQuery, IReadOnlyList<StatutEleveDto>>
{
    private readonly IStatutEleveRepository _statutsEleves;

    public ObtenirStatutsElevesHandler(IStatutEleveRepository statutsEleves) => _statutsEleves = statutsEleves;

    public async Task<IReadOnlyList<StatutEleveDto>> Handle(ObtenirStatutsElevesQuery request, CancellationToken ct)
    {
        var statuts = await _statutsEleves.ObtenirTousAsync(request.EtablissementId, ct);
        return statuts
            .Select(s => new StatutEleveDto(s.Id, s.Code, s.Libelle, s.Systeme, s.CompteCommeActif))
            .ToList();
    }
}
