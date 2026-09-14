using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfStatutEnseignantRepository : IStatutEnseignantRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfStatutEnseignantRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<StatutEnseignant?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.StatutsEnseignants.SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<StatutEnseignant>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.StatutsEnseignants.Where(s => s.EtablissementId == null || s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(StatutEnseignant statutEnseignant) => _contexte.StatutsEnseignants.Add(statutEnseignant);
}
