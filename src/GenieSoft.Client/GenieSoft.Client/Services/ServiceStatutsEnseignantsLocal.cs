using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStatutEnseignantRepository, en remplacement de ServiceStatutsEnseignants (HTTP).</summary>
public sealed class ServiceStatutsEnseignantsLocal : IStatutEnseignantRepository
{
    public async Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEnseignantRepository(contexte);
        var statuts = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return statuts.Select(s => new StatutEnseignantApiDto(s.Id, s.Code, s.Libelle, s.Systeme)).ToList();
    }
}
