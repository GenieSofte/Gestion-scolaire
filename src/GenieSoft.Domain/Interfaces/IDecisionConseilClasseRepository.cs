using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

/// <summary>Lecture des décisions du conseil de classe côté serveur (spec 2026-11-06) : les synthèses officielles y lisent la note de conduite.</summary>
public interface IDecisionConseilClasseRepository
{
    Task<IReadOnlyList<DecisionConseilClasse>> ObtenirParClassePeriodeAsync(Guid etablissementId, Guid classeId, Guid periodeId, CancellationToken ct);
}
