using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfGrilleTarifaireRepository : IGrilleTarifaireRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfGrilleTarifaireRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<GrilleTarifaire?> ObtenirParCombinaisonAsync(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Secteur secteur, TypeEnseignement typeEnseignement, CancellationToken ct) =>
        _contexte.GrillesTarifaires.SingleOrDefaultAsync(g =>
            g.EtablissementId == etablissementId && g.TypeFraisId == typeFraisId && g.PeriodeFraisId == periodeFraisId &&
            g.Secteur == secteur && g.TypeEnseignement == typeEnseignement, ct);

    public async Task<IReadOnlyList<GrilleTarifaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.GrillesTarifaires.Where(g => g.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(GrilleTarifaire grilleTarifaire) => _contexte.GrillesTarifaires.Add(grilleTarifaire);
}
