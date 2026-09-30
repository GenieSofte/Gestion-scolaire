using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IInscriptionRepository
{
    Task<Inscription?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Inscription>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    Task<bool> ExisteInscriptionPourAnneeAsync(Guid eleveId, Guid anneeScolaireId, Guid etablissementId, CancellationToken ct);
    void Ajouter(Inscription inscription);
}
