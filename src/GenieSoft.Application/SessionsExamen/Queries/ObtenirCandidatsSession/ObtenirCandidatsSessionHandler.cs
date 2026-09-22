using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Queries.ObtenirCandidatsSession;

public sealed class ObtenirCandidatsSessionHandler : IRequestHandler<ObtenirCandidatsSessionQuery, IReadOnlyList<CandidatExamenDto>>
{
    private readonly ICandidatExamenRepository _candidats;

    public ObtenirCandidatsSessionHandler(ICandidatExamenRepository candidats) => _candidats = candidats;

    public async Task<IReadOnlyList<CandidatExamenDto>> Handle(ObtenirCandidatsSessionQuery request, CancellationToken ct)
    {
        var candidats = await _candidats.ObtenirParSessionAsync(request.SessionExamenId, request.EtablissementId, ct);
        return candidats.Select(c => new CandidatExamenDto(c.Id, c.EleveId, c.ClasseId, c.Resultat)).ToList();
    }
}
