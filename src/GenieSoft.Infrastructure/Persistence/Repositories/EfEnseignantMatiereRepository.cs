using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEnseignantMatiereRepository : IEnseignantMatiereRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEnseignantMatiereRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<EnseignantMatiere>> ObtenirParEnseignantAsync(Guid enseignantId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.EnseignantsMatieres
            .Where(em => em.EnseignantId == enseignantId && em.EtablissementId == etablissementId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EnseignantMatiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.EnseignantsMatieres.Where(em => em.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(EnseignantMatiere enseignantMatiere) => _contexte.EnseignantsMatieres.Add(enseignantMatiere);

    public void Supprimer(EnseignantMatiere enseignantMatiere) => _contexte.EnseignantsMatieres.Remove(enseignantMatiere);
}
