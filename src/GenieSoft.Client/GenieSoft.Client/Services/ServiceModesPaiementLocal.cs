using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IModePaiementRepository.</summary>
public sealed class ServiceModesPaiementLocal : IModePaiementRepository
{
    public async Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var modes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return modes.Select(m => new ModePaiementApiDto(m.Id, m.Code, m.Libelle, m.Systeme, m.EtablissementId)).ToList();
    }

    public async Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var mode = new ModePaiement(requete.Code, requete.Libelle, systeme: false, ConfigurationClient.Actuelle.EtablissementId);

        repository.Ajouter(mode);
        await contexte.SaveChangesAsync(ct);

        return mode.Id;
    }
}
