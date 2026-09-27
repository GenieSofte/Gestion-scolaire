using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfSessionExamenRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalSessionExamenRepository : ISessionExamenRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalSessionExamenRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<SessionExamen?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.SessionsExamen.SingleOrDefaultAsync(s => s.Id == id && s.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<SessionExamen>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SessionsExamen.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SessionExamen sessionExamen) => _contexte.SessionsExamen.Add(sessionExamen);
}
