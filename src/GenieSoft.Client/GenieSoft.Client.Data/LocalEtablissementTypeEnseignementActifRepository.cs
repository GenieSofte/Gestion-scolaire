using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEtablissementTypeEnseignementActifRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEtablissementTypeEnseignementActifRepository : IEtablissementTypeEnseignementActifRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEtablissementTypeEnseignementActifRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<EtablissementTypeEnseignementActif?> ObtenirParTypeAsync(Guid etablissementId, TypeEnseignement typeEnseignement, CancellationToken ct) =>
        _contexte.EtablissementsTypesEnseignementActifs.SingleOrDefaultAsync(e => e.EtablissementId == etablissementId && e.TypeEnseignement == typeEnseignement && !e.EstSupprime, ct);

    public async Task<IReadOnlyList<EtablissementTypeEnseignementActif>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.EtablissementsTypesEnseignementActifs.Where(e => e.EtablissementId == etablissementId && !e.EstSupprime).ToListAsync(ct);

    public void Ajouter(EtablissementTypeEnseignementActif etablissementTypeEnseignementActif) =>
        _contexte.EtablissementsTypesEnseignementActifs.Add(etablissementTypeEnseignementActif);
}
