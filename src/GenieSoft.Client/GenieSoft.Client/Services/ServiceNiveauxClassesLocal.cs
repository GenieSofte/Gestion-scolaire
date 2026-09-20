using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'INiveauClasseRepository, en remplacement de ServiceNiveauxClasses (HTTP).</summary>
public sealed class ServiceNiveauxClassesLocal : INiveauClasseRepository
{
    public async Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return niveaux.Select(n => new NiveauClasseApiDto(n.Id, n.Nom, (CycleApi)n.Cycle)).ToList();
    }
}
