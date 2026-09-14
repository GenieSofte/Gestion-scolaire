using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPaysRepository : IPaysRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPaysRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Pays?> ObtenirParCodeAsync(string code, CancellationToken ct) =>
        _contexte.Pays.SingleOrDefaultAsync(p => p.Code == code, ct);

    public void Ajouter(Pays pays) => _contexte.Pays.Add(pays);
}
