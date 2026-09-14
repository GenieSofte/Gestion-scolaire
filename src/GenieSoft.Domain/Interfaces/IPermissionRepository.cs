using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPermissionRepository
{
    Task<IReadOnlyList<Permission>> ObtenirParRolesAsync(IEnumerable<Guid> roleIds, CancellationToken ct);
}
