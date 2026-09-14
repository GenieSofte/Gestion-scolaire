using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.IncidentsDisciplinaires.Queries.ObtenirIncidentsDisciplinaires;

public sealed class ObtenirIncidentsDisciplinairesHandler : IRequestHandler<ObtenirIncidentsDisciplinairesQuery, IReadOnlyList<IncidentDisciplinaireDto>>
{
    private readonly IIncidentDisciplinaireRepository _incidents;

    public ObtenirIncidentsDisciplinairesHandler(IIncidentDisciplinaireRepository incidents) => _incidents = incidents;

    public async Task<IReadOnlyList<IncidentDisciplinaireDto>> Handle(ObtenirIncidentsDisciplinairesQuery request, CancellationToken ct)
    {
        var incidents = await _incidents.ObtenirTousAsync(request.EtablissementId, ct);
        return incidents.Select(i => new IncidentDisciplinaireDto(
            i.Id, i.EleveId, i.ClasseId, i.Date, i.Lieu, i.TypeIncidentId, i.Gravite, i.Description, i.Statut)).ToList();
    }
}
