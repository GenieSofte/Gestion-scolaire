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
        var ids = roleIds.ToList();
        if (ids.Count == 0)
            return Array.Empty<Permission>();

        return await _contexte.RolePermissions
            .Where(rp => ids.Contains(rp.RoleId))
            .Join(_contexte.Permissions, rp => rp.PermissionId, p => p.Id, (rp, p) => p)
            .Distinct()
            .ToListAsync(ct);
    }
}
