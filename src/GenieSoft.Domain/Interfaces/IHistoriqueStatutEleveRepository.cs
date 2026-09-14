using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IHistoriqueStatutEleveRepository
{
    Task<IReadOnlyList<HistoriqueStatutEleve>> ObtenirTousAsync(Guid eleveId, Guid etablissementId, CancellationToken ct);
    void Ajouter(HistoriqueStatutEleve historiqueStatutEleve);
}
