using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfMotifAbsenceRepository : IMotifAbsenceRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfMotifAbsenceRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<MotifAbsence?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.MotifsAbsence.SingleOrDefaultAsync(m => m.Id == id && !m.EstSupprime, ct);

    public async Task<IReadOnlyList<MotifAbsence>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.MotifsAbsence
            .Where(m => !m.EstSupprime && (m.EtablissementId == null || m.EtablissementId == etablissementId))
            .ToListAsync(ct);

    public void Ajouter(MotifAbsence motifAbsence) => _contexte.MotifsAbsence.Add(motifAbsence);
}
