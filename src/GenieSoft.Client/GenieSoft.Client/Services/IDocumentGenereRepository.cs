using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture/écriture des documents générés (attestations,
/// certificats, cartes scolaires), portée aujourd'hui par
/// <see cref="ServiceDocumentsGeneres"/> (appels HTTP réels vers
/// api/documents-generes).</summary>
public interface IDocumentGenereRepository
{
    Task<IReadOnlyList<DocumentGenereApiDto>> ObtenirDocumentsGeneresAsync(CancellationToken ct);
    Task<Guid> CreerDocumentGenereAsync(CreerDocumentGenereApiRequest requete, CancellationToken ct);
    Task SupprimerDocumentGenereAsync(Guid id, CancellationToken ct);
}
