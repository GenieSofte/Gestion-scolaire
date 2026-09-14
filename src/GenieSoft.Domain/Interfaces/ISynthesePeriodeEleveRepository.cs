using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface ISynthesePeriodeEleveRepository
{
    Task<IReadOnlyList<SynthesePeriodeEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(SynthesePeriodeEleve synthesePeriodeEleve);
    void Supprimer(SynthesePeriodeEleve synthesePeriodeEleve);
}
