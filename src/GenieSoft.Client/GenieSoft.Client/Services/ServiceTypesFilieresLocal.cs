using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITypeFiliereRepository (Client.Services).</summary>
public sealed class ServiceTypesFilieresLocal : ITypeFiliereRepository
{
    public async Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFiliereRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeFiliereApiDto(t.Id, t.Code, t.Nom, t.Systeme)).ToList();
    }

    public async Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFiliereRepository(contexte);
        var type = new TypeFiliere(requete.Code, requete.Nom, systeme: false, ConfigurationClient.Actuelle.EtablissementId);

        repository.Ajouter(type);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }
}
