using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStatutEleveRepository, en remplacement de ServiceStatutsEleves (HTTP).</summary>
public sealed class ServiceStatutsElevesLocal : IStatutEleveRepository
{
    public async Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEleveRepository(contexte);
        var statuts = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return statuts
            .Select(s => new StatutEleveApiDto(s.Id, s.Code, s.Libelle, s.Systeme))
            .ToList();
    }
}
