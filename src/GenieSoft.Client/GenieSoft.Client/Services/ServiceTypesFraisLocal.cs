using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITypeFraisRepository (Client.Services).</summary>
public sealed class ServiceTypesFraisLocal : ITypeFraisRepository
{
    public async Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeFraisApiDto(t.Id, t.Nom, t.Code, t.Obligatoire, t.Recurrent, t.MontantDefaut, t.Systeme, t.EtablissementId)).ToList();
    }

    public async Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFraisRepository(contexte);
        var type = new TypeFrais(
            requete.Nom, requete.Code, requete.Obligatoire, requete.Recurrent, requete.MontantDefaut,
            systeme: false, ConfigurationClient.Actuelle.EtablissementId);

        repository.Ajouter(type);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }
}
