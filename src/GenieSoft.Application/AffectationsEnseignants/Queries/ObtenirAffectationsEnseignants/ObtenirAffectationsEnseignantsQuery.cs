using MediatR;

namespace GenieSoft.Application.AffectationsEnseignants.Queries.ObtenirAffectationsEnseignants;

public sealed record ObtenirAffectationsEnseignantsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AffectationEnseignantDto>>;
