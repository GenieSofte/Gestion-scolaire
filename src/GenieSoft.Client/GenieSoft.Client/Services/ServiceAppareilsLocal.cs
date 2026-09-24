using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IAppareilRepository (Client.Services) — lecture
/// seule, aucune création côté Paramètres (un appareil se crée implicitement à sa première
/// synchro).</summary>
public sealed class ServiceAppareilsLocal : IAppareilRepository
{
    public async Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAppareilRepository(contexte);
        var appareils = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return appareils.Select(a => new AppareilApiDto(a.Id, a.NomAppareil, a.TypeAppareil, a.DerniereSync)).ToList();
    }
}
