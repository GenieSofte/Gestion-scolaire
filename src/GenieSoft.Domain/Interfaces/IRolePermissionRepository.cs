using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IRolePermissionRepository
{
    Task<IReadOnlyList<RolePermission>> ObtenirParRoleAsync(Guid roleId, CancellationToken ct);
    void Ajouter(RolePermission rolePermission);
}
