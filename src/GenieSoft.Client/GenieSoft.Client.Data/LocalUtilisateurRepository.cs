using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfUtilisateurRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalUtilisateurRepository : IUtilisateurRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalUtilisateurRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Utilisateur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Utilisateurs.SingleOrDefaultAsync(u => u.Id == id && u.EtablissementId == etablissementId, ct);

    public Task<Utilisateur?> ObtenirParNomUtilisateurAsync(string nomUtilisateur, Guid etablissementId, CancellationToken ct) =>
        _contexte.Utilisateurs.SingleOrDefaultAsync(u => u.NomUtilisateur == nomUtilisateur && u.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Utilisateur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Utilisateurs.Where(u => u.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Utilisateur utilisateur) => _contexte.Utilisateurs.Add(utilisateur);
}
