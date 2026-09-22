using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des types d'évaluation (Interrogation, Devoir,
/// Composition, Examen…), portée soit par <see cref="ServiceTypesEvaluation"/>
/// (appel HTTP réel) soit par <see cref="ServiceTypesEvaluationLocal"/>
/// (SQLite local, source de vérité hors-ligne). La création a été ajoutée le
/// 2026-09-21 (refonte Paramètres, onglet Académique) — aucune suppression
/// n'existe côté serveur, un type d'évaluation créé reste définitivement
/// disponible.</summary>
public interface ITypeEvaluationRepository
{
    Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct);

    Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct);

    Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct);

    Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct);
}
