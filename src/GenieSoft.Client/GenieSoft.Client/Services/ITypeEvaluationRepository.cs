using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des types d'évaluation (Interrogation,
/// Devoir, Composition, Examen…), portée aujourd'hui par
/// <see cref="ServiceTypesEvaluation"/> (appel HTTP réel). Lecture seule ici
/// : leur gestion (créer/modifier/archiver) relève des Paramètres
/// académiques, hors périmètre de l'écran Notes.</summary>
public interface ITypeEvaluationRepository
{
    Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct);
}
