using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IDocumentEleveRepository — lecture
/// seule, voir l'interface.</summary>
public sealed class ServiceDocumentsEleveLocal : IDocumentEleveRepository
{
    public async Task<IReadOnlyList<DocumentEleveApiDto>> ObtenirDocumentsEleveAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalDocumentEleveRepository(contexte);
        var documents = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return documents.Select(d => new DocumentEleveApiDto(
            d.Id, d.EleveId, d.TypeDocumentId, d.Fourni, d.CheminFichier)).ToList();
    }
}
