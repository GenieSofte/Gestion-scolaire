using MediatR;

namespace GenieSoft.Application.Eleves.Queries.ObtenirHistoriqueStatutEleve;

public sealed record ObtenirHistoriqueStatutEleveQuery(Guid EtablissementId, Guid EleveId) : IRequest<IReadOnlyList<HistoriqueStatutEleveDto>>;
