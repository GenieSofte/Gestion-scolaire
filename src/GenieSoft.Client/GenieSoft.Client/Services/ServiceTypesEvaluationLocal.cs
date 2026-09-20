using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITypeEvaluationRepository.</summary>
public sealed class ServiceTypesEvaluationLocal : ITypeEvaluationRepository
{
    public async Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeEvaluationApiDto(t.Id, t.Code, t.Libelle, t.Systeme)).ToList();
    }
}
