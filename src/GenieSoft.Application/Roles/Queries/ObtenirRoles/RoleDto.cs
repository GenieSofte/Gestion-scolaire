namespace GenieSoft.Application.Roles.Queries.ObtenirRoles;

public sealed record RoleDto(Guid Id, string Code, string Nom, string? Description, bool Systeme);
