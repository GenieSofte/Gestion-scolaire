using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfClasseRepository : IClasseRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfClasseRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Classe?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Classes.SingleOrDefaultAsync(c => c.Id == id && c.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Classe>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Classes.Where(c => c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Classe classe) => _contexte.Classes.Add(classe);
}
