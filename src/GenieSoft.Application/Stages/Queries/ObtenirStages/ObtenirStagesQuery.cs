using MediatR;

namespace GenieSoft.Application.Stages.Queries.ObtenirStages;

public sealed record ObtenirStagesQuery(Guid EtablissementId, Guid? EleveId, Guid? ClasseId, Guid? AnneeScolaireId)
    : IRequest<IReadOnlyList<StageDto>>;
