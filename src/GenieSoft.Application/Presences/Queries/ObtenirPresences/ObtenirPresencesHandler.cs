using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Queries.ObtenirPresences;

public sealed class ObtenirPresencesHandler : IRequestHandler<ObtenirPresencesQuery, IReadOnlyList<PresenceDto>>
{
    private readonly IPresenceRepository _presences;

    public ObtenirPresencesHandler(IPresenceRepository presences) => _presences = presences;

    public async Task<IReadOnlyList<PresenceDto>> Handle(ObtenirPresencesQuery request, CancellationToken ct)
    {
        var presences = await _presences.ObtenirTousAsync(request.EtablissementId, ct);
        return presences.Select(p => new PresenceDto(
            p.Id, p.EleveId, p.ClasseId, p.Date, p.Statut, p.MotifAbsenceId, p.JustificationStatut, p.EnregistrePar, p.MatiereId)).ToList();
    }
}
