using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfPermissionRepository (Infrastructure).</summary>
public sealed class LocalPermissionRepository : IPermissionRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalPermissionRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<Permission>> ObtenirParRolesAsync(IEnumerable<Guid> roleIds, CancellationToken ct)
    {
        var idsRoles = await _contexte.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.PermissionId)
            .Distinct()
            .ToListAsync(ct);

        return await _contexte.Permissions.Where(p => idsRoles.Contains(p.Id)).ToListAsync(ct);
    }
}
