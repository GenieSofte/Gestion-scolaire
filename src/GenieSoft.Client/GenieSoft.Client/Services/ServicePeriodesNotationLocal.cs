using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IPeriodeNotationRepository.</summary>
public sealed class ServicePeriodesNotationLocal : IPeriodeNotationRepository
{
    public async Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periodes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeNotationApiDto(p.Id, p.AnneeScolaireId, p.Nom, p.DateDebut, p.DateFin, p.Cloturee, p.EnCours)).ToList();
    }
}
