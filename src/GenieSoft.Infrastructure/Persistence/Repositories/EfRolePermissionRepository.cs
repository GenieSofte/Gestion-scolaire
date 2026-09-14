using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfRolePermissionRepository : IRolePermissionRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfRolePermissionRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<RolePermission>> ObtenirParRoleAsync(Guid roleId, CancellationToken ct) =>
        await _contexte.RolePermissions.Where(rp => rp.RoleId == roleId).ToListAsync(ct);

    public void Ajouter(RolePermission rolePermission) => _contexte.RolePermissions.Add(rolePermission);
}
