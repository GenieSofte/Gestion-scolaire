using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfRoleRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalRoleRepository : IRoleRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalRoleRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<Role?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.Roles.SingleOrDefaultAsync(r => r.Id == id, ct);

    public Task<Role?> ObtenirParCodeSystemeAsync(string code, CancellationToken ct) =>
        _contexte.Roles.SingleOrDefaultAsync(r => r.Code == code && r.Systeme, ct);

    public async Task<IReadOnlyList<Role>> ObtenirDisponiblesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Roles.Where(r => r.Systeme || r.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Role role) => _contexte.Roles.Add(role);
}
