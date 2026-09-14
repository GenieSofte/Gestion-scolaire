using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ISyntheseBulletinRepository
{
    Task<IReadOnlyList<SyntheseBulletin>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(SyntheseBulletin syntheseBulletin);
}
