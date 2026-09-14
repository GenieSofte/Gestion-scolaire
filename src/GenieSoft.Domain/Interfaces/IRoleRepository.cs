using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IRoleRepository
{
    Task<Role?> ObtenirParIdAsync(Guid id, CancellationToken ct);
    Task<Role?> ObtenirParCodeSystemeAsync(string code, CancellationToken ct);
    void Ajouter(Role role);
}
