using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Stages.Queries.ObtenirStages;

public sealed class ObtenirStagesHandler : IRequestHandler<ObtenirStagesQuery, IReadOnlyList<StageDto>>
{
    private readonly IStageRepository _stages;

    public ObtenirStagesHandler(IStageRepository stages) => _stages = stages;

    public async Task<IReadOnlyList<StageDto>> Handle(ObtenirStagesQuery request, CancellationToken ct)
    {
        var stages = (await _stages.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(s => !request.EleveId.HasValue || s.EleveId == request.EleveId)
            .Where(s => !request.ClasseId.HasValue || s.ClasseId == request.ClasseId)
            .Where(s => !request.AnneeScolaireId.HasValue || s.AnneeScolaireId == request.AnneeScolaireId);

        return stages
            .Select(s => new StageDto(
                s.Id, s.EleveId, s.ClasseId, s.AnneeScolaireId, s.NomEntreprise, s.AdresseEntreprise, s.ThemeStage,
                s.EnseignantTuteurId, s.NomMaitreStage, s.TelephoneMaitreStage, s.EmailMaitreStage,
                s.DateDebut, s.DateFin, s.NoteFinale, s.NoteSur, s.Appreciation, s.EstSupprime))
            .ToList();
    }
}
