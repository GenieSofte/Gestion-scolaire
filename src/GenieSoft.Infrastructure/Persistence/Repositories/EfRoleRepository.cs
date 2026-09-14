using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfRoleRepository : IRoleRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfRoleRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Role?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.Roles.SingleOrDefaultAsync(r => r.Id == id, ct);

    public Task<Role?> ObtenirParCodeSystemeAsync(string code, CancellationToken ct) =>
        _contexte.Roles.SingleOrDefaultAsync(r => r.Code == code && r.Systeme, ct);

    public void Ajouter(Role role) => _contexte.Roles.Add(role);
}
