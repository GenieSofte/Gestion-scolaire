using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des types de document (Carte scolaire, Bulletin,
/// Diplôme, Contrat de travail…), portée aujourd'hui par
/// <see cref="ServiceTypesDocument"/> (appel HTTP réel) — lecture seule,
/// aucun écran ne crée de type de document pour l'instant.</summary>
public interface ITypeDocumentRepository
{
    Task<IReadOnlyList<TypeDocumentApiDto>> ObtenirTypesDocumentAsync(CancellationToken ct);
}
