using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEcheancierRepository.</summary>
public sealed class ServiceEcheanciersLocal : IEcheancierRepository
{
    public async Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEcheancierRepository(contexte);
        var echeanciers = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return echeanciers.Select(e => new EcheancierApiDto(
            e.Id, e.EleveId, e.TypeFraisId, e.PeriodeFraisId, e.MontantTotal, e.Echeance, e.MontantPaye, e.Solde, (StatutEcheancierApi)e.Statut)).ToList();
    }
}
