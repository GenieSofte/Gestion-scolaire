using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfMatiereRepository : IMatiereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfMatiereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    /// <summary>Ne filtre plus "!EstSupprime" depuis le Point 10.1 de l'audit (2026-10-19,
    /// mécanisme Archiver/Réactiver) : une matière archivée doit rester trouvable (pour la
    /// réactiver, et pour que les bulletins déjà générés résolvent toujours son nom). Chaque
    /// appelant qui crée une NOUVELLE affectation/évaluation/coefficient/créneau/présence
    /// référençant une matière vérifie désormais explicitement `EstSupprime` lui-même (même
    /// convention que CategorieDepense/ModePaiement, jamais filtrés au niveau du repository).</summary>
    public Task<Matiere?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Matieres.SingleOrDefaultAsync(m => m.Id == id && m.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Matiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Matieres.Where(m => m.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Matiere matiere) => _contexte.Matieres.Add(matiere);
}
