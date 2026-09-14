using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IModePaiementRepository
{
    Task<ModePaiement?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ModePaiement>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct);
    void Ajouter(ModePaiement modePaiement);
}
