using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCodeSecoursRepository : ICodeSecoursRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfCodeSecoursRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<CodeSecours>> ObtenirParUtilisateurAsync(Guid utilisateurId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.CodesSecours.Where(c => c.UtilisateurId == utilisateurId && c.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(CodeSecours code) => _contexte.CodesSecours.Add(code);

    public void Supprimer(CodeSecours code) => _contexte.CodesSecours.Remove(code);
}
