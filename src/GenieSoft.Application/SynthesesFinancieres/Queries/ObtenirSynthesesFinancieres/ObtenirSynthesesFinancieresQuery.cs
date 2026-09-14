using MediatR;

namespace GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;

public sealed record ObtenirSynthesesFinancieresQuery(Guid EtablissementId) : IRequest<IReadOnlyList<SyntheseFinanciereEleveDto>>;
