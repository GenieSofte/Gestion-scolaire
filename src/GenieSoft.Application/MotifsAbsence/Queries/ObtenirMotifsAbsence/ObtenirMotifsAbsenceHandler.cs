using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.MotifsAbsence.Queries.ObtenirMotifsAbsence;

public sealed class ObtenirMotifsAbsenceHandler : IRequestHandler<ObtenirMotifsAbsenceQuery, IReadOnlyList<MotifAbsenceDto>>
{
    private readonly IMotifAbsenceRepository _motifs;

    public ObtenirMotifsAbsenceHandler(IMotifAbsenceRepository motifs) => _motifs = motifs;

    public async Task<IReadOnlyList<MotifAbsenceDto>> Handle(ObtenirMotifsAbsenceQuery request, CancellationToken ct)
    {
        var motifs = await _motifs.ObtenirTousAsync(request.EtablissementId, ct);
        return motifs.Select(m => new MotifAbsenceDto(m.Id, m.Code, m.Libelle, m.Systeme, m.EtablissementId)).ToList();
    }
}
