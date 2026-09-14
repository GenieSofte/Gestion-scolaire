using MediatR;

namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;

public sealed record ObtenirUtilisateursQuery(Guid EtablissementId) : IRequest<IReadOnlyList<UtilisateurResumeDto>>;
