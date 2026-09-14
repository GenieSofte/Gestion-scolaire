using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IBaremeNotationRepository
{
    Task<BaremeNotation?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<BaremeNotation>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(BaremeNotation baremeNotation);
}
