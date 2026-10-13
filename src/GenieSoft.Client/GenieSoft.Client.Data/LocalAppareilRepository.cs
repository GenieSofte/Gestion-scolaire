using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfAppareilRepository (Infrastructure) — même contrat.</summary>
public sealed class LocalAppareilRepository : IAppareilRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalAppareilRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Appareil?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Appareils.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Appareil>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Appareils.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Appareil appareil) => _contexte.Appareils.Add(appareil);

    public Task<Appareil?> ObtenirParEmpreinteAsync(Guid etablissementId, string empreinteMaterielle, Guid exclureAppareilId, CancellationToken ct) =>
        _contexte.Appareils
            .Where(a => a.EtablissementId == etablissementId && a.Id != exclureAppareilId
                && (a.EmpreinteMaterielle == empreinteMaterielle || a.EmpreinteSecondaire == empreinteMaterielle))
            .OrderByDescending(a => a.DateModification)
            .FirstOrDefaultAsync(ct);
}
