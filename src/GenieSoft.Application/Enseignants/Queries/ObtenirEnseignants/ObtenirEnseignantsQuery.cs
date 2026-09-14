using MediatR;

namespace GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;

public sealed record ObtenirEnseignantsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<EnseignantDto>>;
