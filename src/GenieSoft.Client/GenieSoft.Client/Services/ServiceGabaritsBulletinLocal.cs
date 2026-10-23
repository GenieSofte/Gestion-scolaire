using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IGabaritBulletinRepository (Client.Services).</summary>
public sealed class ServiceGabaritsBulletinLocal : IGabaritBulletinRepository
{
    public async Task<IReadOnlyList<GabaritBulletinApiDto>> ObtenirGabaritsBulletinAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalGabaritBulletinRepository(contexte);
        var gabarits = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return gabarits.Select(g => new GabaritBulletinApiDto(
            g.Id, g.Nom, g.EnteteHtml, g.PiedPageHtml, g.ConfigurationMisePage, g.ParDefaut, g.Systeme,
            g.EtablissementId, g.ValidationAvantPublication, g.Definition, g.Version, g.Famille, g.Archive)).ToList();
    }
}
