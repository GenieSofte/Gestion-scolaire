using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IJournalSynchronisationRepository.</summary>
public sealed class ServiceJournalSynchronisationLocal : IJournalSynchronisationRepository
{
    public async Task<DateTime?> ObtenirDerniereSynchronisationReussieAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalJournalSynchronisationRepository(contexte);
        var journaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        var reussies = journaux
            .Where(j => j.Statut == StatutSynchronisation.Terminee && j.FinSync is not null)
            .Select(j => j.FinSync!.Value)
            .ToList();

        return reussies.Count == 0 ? null : reussies.Max();
    }
}
