using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Eleves.Queries.ObtenirEleves;

public sealed class ObtenirElevesHandler : IRequestHandler<ObtenirElevesQuery, IReadOnlyList<EleveDto>>
{
    private readonly IEleveRepository _eleves;

    public ObtenirElevesHandler(IEleveRepository eleves) => _eleves = eleves;

    public async Task<IReadOnlyList<EleveDto>> Handle(ObtenirElevesQuery request, CancellationToken ct)
    {
        var eleves = await _eleves.ObtenirTousAsync(request.EtablissementId, ct);
        return eleves
            .Select(e => new EleveDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif, e.Sexe, e.DateNaissance))
            .ToList();
    }
}
