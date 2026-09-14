using MediatR;

namespace GenieSoft.Application.HistoriqueScolaire.Queries.ObtenirHistoriqueScolaire;

public sealed record ObtenirHistoriqueScolaireQuery(Guid EtablissementId) : IRequest<IReadOnlyList<HistoriqueScolaireDto>>;
