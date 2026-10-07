using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Roles.Queries.ObtenirRoles;

/// <summary>Rôles système (Administrateur, Enseignant, Secrétariat, Comptable, Vie scolaire) plus,
/// le jour où ce besoin apparaîtra, les rôles personnalisés de cet établissement — voir
/// IRoleRepository.ObtenirDisponiblesAsync.</summary>
public sealed class ObtenirRolesHandler : IRequestHandler<ObtenirRolesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IRoleRepository _roles;

    public ObtenirRolesHandler(IRoleRepository roles) => _roles = roles;

    public async Task<IReadOnlyList<RoleDto>> Handle(ObtenirRolesQuery request, CancellationToken ct)
    {
        var roles = await _roles.ObtenirDisponiblesAsync(request.EtablissementId, ct);
        return roles
            .Select(r => new RoleDto(r.Id, r.Code, r.Nom, r.Description, r.Systeme))
            .OrderBy(r => r.Nom)
            .ToList();
    }
}
