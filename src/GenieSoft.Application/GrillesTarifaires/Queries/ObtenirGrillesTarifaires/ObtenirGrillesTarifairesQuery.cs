using MediatR;

namespace GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires;

public sealed record ObtenirGrillesTarifairesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<GrilleTarifaireDto>>;
