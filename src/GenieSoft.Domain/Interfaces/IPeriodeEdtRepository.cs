using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPeriodeEdtRepository
{
    Task<PeriodeEdt?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    /// <summary>Périodes non archivées de la classe, triées par date de début.</summary>
    Task<IReadOnlyList<PeriodeEdt>> ObtenirParClasseAsync(Guid classeId, Guid etablissementId, CancellationToken ct);
    void Ajouter(PeriodeEdt periode);
}
