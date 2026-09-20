using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IModePaiementRepository.</summary>
public sealed class ServiceModesPaiementLocal : IModePaiementRepository
{
    public async Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var modes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return modes.Select(m => new ModePaiementApiDto(m.Id, m.Code, m.Libelle, m.Systeme)).ToList();
    }
}
