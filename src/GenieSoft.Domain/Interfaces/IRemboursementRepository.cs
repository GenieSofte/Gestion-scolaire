using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IRemboursementRepository
{
    Task<bool> NumeroExisteAsync(string numeroPiece, Guid etablissementId, CancellationToken ct);
    void Ajouter(Remboursement remboursement);
}
