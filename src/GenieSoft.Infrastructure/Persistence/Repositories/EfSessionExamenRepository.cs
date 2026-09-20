using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfSessionExamenRepository : ISessionExamenRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfSessionExamenRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<SessionExamen?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.SessionsExamen.SingleOrDefaultAsync(s => s.Id == id && s.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<SessionExamen>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SessionsExamen.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SessionExamen sessionExamen) => _contexte.SessionsExamen.Add(sessionExamen);
}
