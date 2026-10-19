using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfStageRepository : IStageRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfStageRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    /// <summary>Ne filtre plus "!EstSupprime" depuis le Point 9.1 de l'audit (2026-10-19,
    /// mécanisme Archiver/Réactiver) : un stage archivé doit rester trouvable pour pouvoir
    /// être réactivé — même convention que CategorieDepense/ModePaiement/Matiere (Point
    /// 10.1), jamais filtrés au niveau du repository.</summary>
    public Task<Stage?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Stages.SingleOrDefaultAsync(s => s.Id == id && s.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Stage>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Stages.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Stage stage) => _contexte.Stages.Add(stage);
}
