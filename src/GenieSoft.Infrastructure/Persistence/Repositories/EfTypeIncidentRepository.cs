using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfTypeIncidentRepository : ITypeIncidentRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfTypeIncidentRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<TypeIncident?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.TypesIncident.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TypeIncident>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.TypesIncident.Where(t => t.EtablissementId == null || t.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(TypeIncident typeIncident) => _contexte.TypesIncident.Add(typeIncident);
}
