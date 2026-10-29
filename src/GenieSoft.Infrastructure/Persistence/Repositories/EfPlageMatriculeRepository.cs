using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPlageMatriculeRepository : IPlageMatriculeRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPlageMatriculeRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<long?> DernierNumeroAsync(Guid etablissementId, string cle, CancellationToken ct) =>
        await _contexte.PlagesMatricule.Where(p => p.EtablissementId == etablissementId && p.Cle == cle).MaxAsync(p => (long?)p.Fin, ct);

    public Task<PlageMatricule?> ObtenirParDemandeAsync(Guid etablissementId, Guid demandeId, CancellationToken ct) =>
        _contexte.PlagesMatricule.FirstOrDefaultAsync(p => p.EtablissementId == etablissementId && p.DemandeId == demandeId, ct);

    public void Ajouter(PlageMatricule plage) => _contexte.PlagesMatricule.Add(plage);
}
