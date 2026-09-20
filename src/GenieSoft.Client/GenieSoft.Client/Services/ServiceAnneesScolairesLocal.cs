using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IAnneeScolaireRepository, en remplacement de ServiceAnneesScolaires (HTTP).</summary>
public sealed class ServiceAnneesScolairesLocal : IAnneeScolaireRepository
{
    public async Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annees = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return annees.Select(a => new AnneeScolaireApiDto(a.Id, a.Libelle, a.DateDebut, a.DateFin)).ToList();
    }
}
