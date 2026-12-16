using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEtablissementRepository : IEtablissementRepository, IEtablissementsParPaysRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEtablissementRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Etablissement?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.Etablissements.SingleOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<Etablissement>> ObtenirParPaysAsync(Guid paysId, CancellationToken ct) =>
        await _contexte.Etablissements.Where(e => e.PaysId == paysId).ToListAsync(ct);

    public void Ajouter(Etablissement etablissement) => _contexte.Etablissements.Add(etablissement);

    public Task<bool> ExisteCodeEcoleCarteAsync(string code, CancellationToken ct) =>
        _contexte.Etablissements.IgnoreQueryFilters().AnyAsync(e => e.CodeEcoleCarte == code, ct);
}
