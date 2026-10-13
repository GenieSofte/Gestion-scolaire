using System.Collections.Generic;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly GenieSoftDbContext _contexte;

    public EfUnitOfWork(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<int> EnregistrerAsync(CancellationToken ct) => _contexte.SaveChangesAsync(ct);

    public void AbandonnerChangements() => _contexte.ChangeTracker.Clear();

    public ISet<EntiteBase> EntitesSynchroniseesEnCours => _contexte.EntitesSynchroniseesEnCours;
}
