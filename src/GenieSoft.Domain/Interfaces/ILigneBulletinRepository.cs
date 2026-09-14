using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ILigneBulletinRepository
{
    Task<IReadOnlyList<LigneBulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(LigneBulletin ligneBulletin);
}
