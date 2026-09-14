using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ElevesTuteurs.Queries.ObtenirElevesTuteurs;

public sealed class ObtenirElevesTuteursHandler : IRequestHandler<ObtenirElevesTuteursQuery, IReadOnlyList<EleveTuteurDto>>
{
    private readonly IEleveTuteurRepository _eleveTuteurs;

    public ObtenirElevesTuteursHandler(IEleveTuteurRepository eleveTuteurs) => _eleveTuteurs = eleveTuteurs;

    public async Task<IReadOnlyList<EleveTuteurDto>> Handle(ObtenirElevesTuteursQuery request, CancellationToken ct)
    {
        var liaisons = await _eleveTuteurs.ObtenirTousAsync(request.EtablissementId, ct);
        return liaisons.Select(l => new EleveTuteurDto(l.Id, l.EleveId, l.TuteurId, l.ContactUrgence, l.OrdrePriorite)).ToList();
    }
}
