using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEleveRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEleveRepository : IEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Eleve?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Eleves.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Eleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Eleves.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Eleve eleve) => _contexte.Eleves.Add(eleve);

    public Task<string?> PorteurMatriculeAsync(Guid etablissementId, string matricule, Guid ignorerId, CancellationToken ct)
    {
        var cle = matricule.Trim().ToUpper();
        return _contexte.Eleves.AsNoTracking()
            .Where(e => e.EtablissementId == etablissementId && e.Id != ignorerId && e.NumeroMatricule != null && e.NumeroMatricule.Trim().ToUpper() == cle)
            .Select(e => e.Prenom + " " + e.Nom).FirstOrDefaultAsync(ct);
    }
}
