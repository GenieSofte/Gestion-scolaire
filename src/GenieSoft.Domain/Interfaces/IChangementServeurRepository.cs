using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IChangementServeurRepository
{
    void Ajouter(ChangementServeur changement);
    Task<bool> ExisteAvecIdChangementClientAsync(Guid etablissementId, Guid idChangementClient, CancellationToken ct);
    Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(Guid etablissementId, long curseur, int tailleMax, CancellationToken ct);
}
