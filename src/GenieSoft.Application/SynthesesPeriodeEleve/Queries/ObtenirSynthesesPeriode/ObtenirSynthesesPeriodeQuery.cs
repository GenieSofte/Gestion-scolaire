using MediatR;

namespace GenieSoft.Application.SynthesesPeriodeEleve.Queries.ObtenirSynthesesPeriode;

public sealed record ObtenirSynthesesPeriodeQuery(Guid EtablissementId, Guid ClasseId, Guid PeriodeId) : IRequest<IReadOnlyList<SynthesePeriodeEleveDto>>;
