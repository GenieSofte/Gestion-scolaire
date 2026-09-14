using MediatR;

namespace GenieSoft.Application.AutorisationsSortie.Queries.ObtenirAutorisationsSortie;

public sealed record ObtenirAutorisationsSortieQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AutorisationSortieDto>>;
