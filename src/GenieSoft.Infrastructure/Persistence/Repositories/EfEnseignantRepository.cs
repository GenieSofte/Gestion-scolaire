using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEnseignantRepository : IEnseignantRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEnseignantRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Enseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Enseignants.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Enseignant>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Enseignants.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public Task<Enseignant?> ObtenirParUtilisateurAsync(Guid utilisateurId, Guid etablissementId, CancellationToken ct) =>
        _contexte.Enseignants.FirstOrDefaultAsync(e => e.UtilisateurId == utilisateurId && e.EtablissementId == etablissementId, ct);

    public void Ajouter(Enseignant enseignant) => _contexte.Enseignants.Add(enseignant);
}
