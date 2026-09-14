using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfSynthesePeriodeEleveRepository : ISynthesePeriodeEleveRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfSynthesePeriodeEleveRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<SynthesePeriodeEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SynthesesPeriodeEleve.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SynthesePeriodeEleve synthesePeriodeEleve) => _contexte.SynthesesPeriodeEleve.Add(synthesePeriodeEleve);

    public void Supprimer(SynthesePeriodeEleve synthesePeriodeEleve) => _contexte.SynthesesPeriodeEleve.Remove(synthesePeriodeEleve);
}
