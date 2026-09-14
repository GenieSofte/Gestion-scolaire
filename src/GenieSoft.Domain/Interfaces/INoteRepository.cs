using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface INoteRepository
{
    Task<Note?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Note>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct);
    void Ajouter(Note note);
}
