using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfAlerteAbsenceRepository : IAlerteAbsenceRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfAlerteAbsenceRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<AlerteAbsence?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.AlertesAbsence.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<AlerteAbsence>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.AlertesAbsence.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(AlerteAbsence alerteAbsence) => _contexte.AlertesAbsence.Add(alerteAbsence);
}
