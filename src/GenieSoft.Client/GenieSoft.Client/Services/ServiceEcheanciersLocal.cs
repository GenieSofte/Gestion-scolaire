using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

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

    public async Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEcheancierRepository(contexte);
        var echeancier = new Echeancier(
            ConfigurationClient.Actuelle.EtablissementId, requete.EleveId, requete.TypeFraisId, requete.PeriodeFraisId,
            requete.MontantTotal, requete.Echeance);

        repository.Ajouter(echeancier);
        await contexte.SaveChangesAsync(ct);

        return echeancier.Id;
    }
}
