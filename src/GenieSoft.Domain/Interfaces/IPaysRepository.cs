using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPaysRepository
{
    Task<Pays?> ObtenirParCodeAsync(string code, CancellationToken ct);
    void Ajouter(Pays pays);
}
