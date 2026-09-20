using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ISyntheseFinanciereRepository, en remplacement de ServiceSynthesesFinancieres (HTTP) — lecture seule.</summary>
public sealed class ServiceSynthesesFinancieresLocal : ISyntheseFinanciereRepository
{
    public async Task<IReadOnlyList<SyntheseFinanciereApiDto>> ObtenirSynthesesFinancieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalSyntheseFinanciereEleveRepository(contexte);
        var syntheses = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return syntheses.Select(s => new SyntheseFinanciereApiDto(
            s.Id, s.EleveId, s.TotalDu, s.TotalPaye, s.SoldeRestant, (StatutPaiementEleveApi)s.StatutPaiement)).ToList();
    }
}
