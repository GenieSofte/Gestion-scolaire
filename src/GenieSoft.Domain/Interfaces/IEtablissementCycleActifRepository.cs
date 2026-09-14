using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Interfaces;

public interface IEtablissementCycleActifRepository
{
    Task<EtablissementCycleActif?> ObtenirParCycleAsync(Guid etablissementId, Cycle cycle, CancellationToken ct);
    Task<IReadOnlyList<EtablissementCycleActif>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(EtablissementCycleActif etablissementCycleActif);
}
