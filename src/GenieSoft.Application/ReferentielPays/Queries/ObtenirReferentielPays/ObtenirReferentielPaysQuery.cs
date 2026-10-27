using MediatR;

namespace GenieSoft.Application.ReferentielPays.Queries.ObtenirReferentielPays;

/// <summary>Toutes les fiches du référentiel, triées par nom de pays.</summary>
public sealed record ObtenirReferentielPaysQuery : IRequest<IReadOnlyList<PaysDto>>;
