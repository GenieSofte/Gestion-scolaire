using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfGrilleTarifaireRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalGrilleTarifaireRepository : IGrilleTarifaireRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalGrilleTarifaireRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<GrilleTarifaire?> ObtenirParCombinaisonAsync(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Secteur secteur, TypeEnseignement typeEnseignement, Guid? niveauClasseId, CancellationToken ct) =>
        _contexte.GrillesTarifaires.SingleOrDefaultAsync(g =>
            g.EtablissementId == etablissementId && g.TypeFraisId == typeFraisId && g.PeriodeFraisId == periodeFraisId &&
            g.Secteur == secteur && g.TypeEnseignement == typeEnseignement && g.NiveauClasseId == niveauClasseId && !g.EstSupprime, ct);

    public Task<GrilleTarifaire?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.GrillesTarifaires.SingleOrDefaultAsync(g => g.Id == id && g.EtablissementId == etablissementId && !g.EstSupprime, ct);

    public async Task<IReadOnlyList<GrilleTarifaire>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.GrillesTarifaires.Where(g => g.EtablissementId == etablissementId && !g.EstSupprime).ToListAsync(ct);

    public void Ajouter(GrilleTarifaire grilleTarifaire) => _contexte.GrillesTarifaires.Add(grilleTarifaire);
}
