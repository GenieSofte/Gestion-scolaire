using MediatR;

namespace GenieSoft.Application.SessionsExamen.Queries.DetecterNouveauxCandidats;

public sealed record DetecterNouveauxCandidatsQuery(Guid EtablissementId, Guid SessionExamenId)
    : IRequest<IReadOnlyList<NouveauCandidatDetecteDto>>;

public sealed record NouveauCandidatDetecteDto(Guid EleveId, Guid ClasseId);
