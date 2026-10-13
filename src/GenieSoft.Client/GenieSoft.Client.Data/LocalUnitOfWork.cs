using System.Collections.Generic;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfUnitOfWork (Infrastructure).</summary>
public sealed class LocalUnitOfWork : IUnitOfWork
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalUnitOfWork(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<int> EnregistrerAsync(CancellationToken ct) => _contexte.SaveChangesAsync(ct);

    public void AbandonnerChangements() => _contexte.ChangeTracker.Clear();

    public ISet<EntiteBase> EntitesSynchroniseesEnCours => _contexte.EntitesSynchroniseesEnCours;
}
