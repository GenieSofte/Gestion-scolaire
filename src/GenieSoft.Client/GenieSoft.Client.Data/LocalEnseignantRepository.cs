using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEnseignantRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEnseignantRepository : IEnseignantRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEnseignantRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Enseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Enseignants.SingleOrDefaultAsync(e => e.Id == id && e.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Enseignant>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Enseignants.Where(e => e.EtablissementId == etablissementId).ToListAsync(ct);

    public Task<Enseignant?> ObtenirParUtilisateurAsync(Guid utilisateurId, Guid etablissementId, CancellationToken ct) =>
        _contexte.Enseignants.FirstOrDefaultAsync(e => e.UtilisateurId == utilisateurId && e.EtablissementId == etablissementId, ct);

    public void Ajouter(Enseignant enseignant) => _contexte.Enseignants.Add(enseignant);
}
