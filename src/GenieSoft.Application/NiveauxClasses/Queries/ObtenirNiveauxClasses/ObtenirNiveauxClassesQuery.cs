using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Queries.ObtenirNiveauxClasses;

public sealed record ObtenirNiveauxClassesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<NiveauClasseDto>>;
