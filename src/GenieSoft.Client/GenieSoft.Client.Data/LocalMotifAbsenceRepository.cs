using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfMotifAbsenceRepository (Infrastructure) — même
/// contrat, même comportement. MotifAbsence est déjà synchronisé vers la base locale
/// (EntitesSynchronisables) depuis l'origine ; ce repository manquait seul (voir
/// RAPPORT.md §58) — sans lui, ServiceMotifsAbsence restait HTTP-only et faisait
/// échouer tout l'écran Présences hors ligne.</summary>
public sealed class LocalMotifAbsenceRepository : IMotifAbsenceRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalMotifAbsenceRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<MotifAbsence?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.MotifsAbsence.SingleOrDefaultAsync(m => m.Id == id && !m.EstSupprime, ct);

    public async Task<IReadOnlyList<MotifAbsence>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.MotifsAbsence
            .Where(m => !m.EstSupprime && (m.EtablissementId == null || m.EtablissementId == etablissementId))
            .ToListAsync(ct);

    public void Ajouter(MotifAbsence motifAbsence) => _contexte.MotifsAbsence.Add(motifAbsence);
}
