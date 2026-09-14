using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPaiementRepository
{
    Task<Paiement?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Paiement>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Paiement paiement);
}
