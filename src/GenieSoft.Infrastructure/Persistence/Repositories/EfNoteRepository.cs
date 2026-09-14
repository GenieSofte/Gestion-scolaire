using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfNoteRepository : INoteRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfNoteRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Note?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Notes.SingleOrDefaultAsync(n => n.Id == id && n.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Note>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Notes.Where(n => n.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Note note) => _contexte.Notes.Add(note);
}
