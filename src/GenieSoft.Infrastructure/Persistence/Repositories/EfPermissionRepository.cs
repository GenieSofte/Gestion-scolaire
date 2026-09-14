using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPermissionRepository : IPermissionRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPermissionRepository(GenieSoftDbContext contexte) => _contexte = contexte;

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
