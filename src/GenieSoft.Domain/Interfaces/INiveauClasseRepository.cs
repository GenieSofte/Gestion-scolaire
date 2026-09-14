using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface INiveauClasseRepository
{
    Task<NiveauClasse?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<NiveauClasse>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(NiveauClasse niveauClasse);
}
