using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IPeriodeFraisRepository (Client.Services).</summary>
public sealed class ServicePeriodesFraisLocal : IPeriodeFraisRepository
{
    public async Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var periodes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeFraisApiDto(p.Id, p.Code, p.Libelle, p.Systeme, p.EtablissementId)).ToList();
    }

    public async Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var periode = new PeriodeFrais(requete.Code, requete.Libelle, systeme: false, ConfigurationClient.Actuelle.EtablissementId);

        repository.Ajouter(periode);
        await contexte.SaveChangesAsync(ct);

        return periode.Id;
    }
}
