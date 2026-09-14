using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfIncidentDisciplinaireRepository : IIncidentDisciplinaireRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfIncidentDisciplinaireRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<IncidentDisciplinaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.IncidentsDisciplinaires.SingleOrDefaultAsync(i => i.Id == id && i.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<IncidentDisciplinaire>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.IncidentsDisciplinaires.Where(i => i.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(IncidentDisciplinaire incidentDisciplinaire) => _contexte.IncidentsDisciplinaires.Add(incidentDisciplinaire);
}
