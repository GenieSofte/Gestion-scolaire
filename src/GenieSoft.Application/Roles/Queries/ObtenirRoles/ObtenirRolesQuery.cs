using MediatR;

namespace GenieSoft.Application.Roles.Queries.ObtenirRoles;

public sealed record ObtenirRolesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<RoleDto>>;
