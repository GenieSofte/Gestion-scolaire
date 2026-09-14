using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AlertesAbsence.Queries.ObtenirAlertesAbsence;

public sealed class ObtenirAlertesAbsenceHandler : IRequestHandler<ObtenirAlertesAbsenceQuery, IReadOnlyList<AlerteAbsenceDto>>
{
    private readonly IAlerteAbsenceRepository _alertes;

    public ObtenirAlertesAbsenceHandler(IAlerteAbsenceRepository alertes) => _alertes = alertes;

    public async Task<IReadOnlyList<AlerteAbsenceDto>> Handle(ObtenirAlertesAbsenceQuery request, CancellationToken ct)
    {
        var alertes = await _alertes.ObtenirTousAsync(request.EtablissementId, ct);
        return alertes.Select(a => new AlerteAbsenceDto(a.Id, a.EleveId, a.TypeAlerte, a.SeuilAtteint, a.Message, a.Statut)).ToList();
    }
}
