using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITypeDocumentRepository — lecture
/// seule, voir l'interface.</summary>
public sealed class ServiceTypesDocumentLocal : ITypeDocumentRepository
{
    public async Task<IReadOnlyList<TypeDocumentApiDto>> ObtenirTypesDocumentAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeDocumentRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeDocumentApiDto(t.Id, t.Nom, t.Obligatoire, t.Systeme)).ToList();
    }
}
