using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.StatutsEnseignants.Queries.ObtenirStatutsEnseignants;

public sealed class ObtenirStatutsEnseignantsHandler : IRequestHandler<ObtenirStatutsEnseignantsQuery, IReadOnlyList<StatutEnseignantDto>>
{
    private readonly IStatutEnseignantRepository _statutsEnseignants;

    public ObtenirStatutsEnseignantsHandler(IStatutEnseignantRepository statutsEnseignants) => _statutsEnseignants = statutsEnseignants;

    public async Task<IReadOnlyList<StatutEnseignantDto>> Handle(ObtenirStatutsEnseignantsQuery request, CancellationToken ct)
    {
        var statuts = await _statutsEnseignants.ObtenirTousAsync(request.EtablissementId, ct);
        return statuts
            .Select(s => new StatutEnseignantDto(s.Id, s.Code, s.Libelle, s.Systeme))
            .ToList();
    }
}
