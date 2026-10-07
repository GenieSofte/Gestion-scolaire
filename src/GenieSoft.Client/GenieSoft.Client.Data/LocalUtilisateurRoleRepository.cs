using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfUtilisateurRoleRepository (Infrastructure).</summary>
public sealed class LocalUtilisateurRoleRepository : IUtilisateurRoleRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalUtilisateurRoleRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<UtilisateurRole>> ObtenirParUtilisateurAsync(Guid utilisateurId, CancellationToken ct) =>
        await _contexte.UtilisateurRoles.Where(ur => ur.UtilisateurId == utilisateurId).ToListAsync(ct);

    public void Ajouter(UtilisateurRole utilisateurRole) => _contexte.UtilisateurRoles.Add(utilisateurRole);

    public void Retirer(UtilisateurRole utilisateurRole) => _contexte.UtilisateurRoles.Remove(utilisateurRole);
}
