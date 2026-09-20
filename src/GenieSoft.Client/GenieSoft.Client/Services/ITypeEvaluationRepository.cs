using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des types d'évaluation (ex. "Devoir", "Composition"), lecture seule — aucun écran ne crée de type d'évaluation dans ce lot.</summary>
public interface ITypeEvaluationRepository
{
    Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct);
}

public sealed record TypeEvaluationApiDto(Guid Id, string Code, string Libelle, bool Systeme);
