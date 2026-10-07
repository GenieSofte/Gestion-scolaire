using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IRoleRepository, composant LocalRoleRepository
/// (Domain) — même dualité HTTP/local que les autres dépôts de ce client.</summary>
public sealed class ServiceRolesLocal : IRoleRepository
{
    public async Task<IReadOnlyList<RoleApiDto>> ObtenirRolesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalRoleRepository(contexte);
        var roles = await repository.ObtenirDisponiblesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return roles.Select(r => new RoleApiDto(r.Id, r.Code, r.Nom, r.Description, r.Systeme)).ToList();
    }
}
