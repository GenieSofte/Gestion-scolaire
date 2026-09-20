using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Queries.ObtenirSessionsExamen;

public sealed class ObtenirSessionsExamenHandler : IRequestHandler<ObtenirSessionsExamenQuery, IReadOnlyList<SessionExamenDto>>
{
    private readonly ISessionExamenRepository _sessions;

    public ObtenirSessionsExamenHandler(ISessionExamenRepository sessions) => _sessions = sessions;

    public async Task<IReadOnlyList<SessionExamenDto>> Handle(ObtenirSessionsExamenQuery request, CancellationToken ct)
    {
        var sessions = await _sessions.ObtenirTousAsync(request.EtablissementId, ct);
        return sessions.Select(s => new SessionExamenDto(s.Id, s.Type, s.AnneeScolaireId, s.Etape)).ToList();
    }
}
