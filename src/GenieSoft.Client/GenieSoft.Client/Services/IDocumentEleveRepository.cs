using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des documents élève, portée aujourd'hui par
/// <see cref="ServiceDocumentsEleve"/> (appel HTTP réel) — lecture seule :
/// aucun écran ne dépose de document élève pour l'instant (contrairement aux
/// documents enseignant, qui ont un vrai stockage binaire — voir
/// DocumentsEleveController côté Api, métadonnées seulement).</summary>
public interface IDocumentEleveRepository
{
    Task<IReadOnlyList<DocumentEleveApiDto>> ObtenirDocumentsEleveAsync(CancellationToken ct);
}
