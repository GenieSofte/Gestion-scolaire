using MediatR;

namespace GenieSoft.Application.StatutsEnseignants.Queries.ObtenirStatutsEnseignants;

public sealed record ObtenirStatutsEnseignantsQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<StatutEnseignantDto>>;
