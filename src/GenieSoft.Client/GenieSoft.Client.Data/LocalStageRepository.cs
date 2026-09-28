using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfStageRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalStageRepository : IStageRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalStageRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Stage?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Stages.SingleOrDefaultAsync(s => s.Id == id && s.EtablissementId == etablissementId && !s.EstSupprime, ct);

    public async Task<IReadOnlyList<Stage>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Stages.Where(s => s.EtablissementId == etablissementId && !s.EstSupprime).ToListAsync(ct);

    public void Ajouter(Stage stage) => _contexte.Stages.Add(stage);
}
