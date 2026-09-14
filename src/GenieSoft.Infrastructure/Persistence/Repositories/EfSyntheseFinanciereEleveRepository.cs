using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfSyntheseFinanciereEleveRepository : ISyntheseFinanciereEleveRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfSyntheseFinanciereEleveRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<SyntheseFinanciereEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SynthesesFinancieresEleve.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SyntheseFinanciereEleve syntheseFinanciereEleve) => _contexte.SynthesesFinancieresEleve.Add(syntheseFinanciereEleve);
}
