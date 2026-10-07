using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des rôles attribuables à un utilisateur (audit RBAC, 2026-10-07),
/// portée aujourd'hui par <see cref="ServiceRolesLocal"/> (SQLite) — même dualité HTTP/local que les
/// autres dépôts de ce client.</summary>
public interface IRoleRepository
{
    Task<IReadOnlyList<RoleApiDto>> ObtenirRolesAsync(CancellationToken ct);
}
