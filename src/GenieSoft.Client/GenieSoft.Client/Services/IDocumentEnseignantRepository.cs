using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les documents d'un enseignant
/// (diplôme, contrat de travail...), portée aujourd'hui par
/// <see cref="ServiceDocumentsEnseignant"/> (appels HTTP réels).</summary>
public interface IDocumentEnseignantRepository
{
    Task<IReadOnlyList<DocumentEnseignantApiDto>> ObtenirDocumentsAsync(Guid enseignantId, CancellationToken ct);
    Task<Guid> DeposerDocumentAsync(Guid enseignantId, string type, string nomFichier, string typeContenu, byte[] contenu, CancellationToken ct);
    Task<(string NomFichier, string TypeContenu, byte[] Contenu)> TelechargerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct);

    /// <summary>Travail 13c : espace occupé par les documents de l'école et quota ; null si inconnu (hors ligne).</summary>
    Task<(long Utilise, long Quota)?> ObtenirEspaceAsync(CancellationToken ct) => Task.FromResult<(long, long)?>(null);
}
