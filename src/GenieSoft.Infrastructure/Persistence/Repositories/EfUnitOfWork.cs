using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly GenieSoftDbContext _contexte;

    public EfUnitOfWork(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<int> EnregistrerAsync(CancellationToken ct) => _contexte.SaveChangesAsync(ct);

    public void AbandonnerChangements() => _contexte.ChangeTracker.Clear();

    public bool ApplicationDistanteEnCours
    {
        get => _contexte.ApplicationDistanteEnCours;
        set => _contexte.ApplicationDistanteEnCours = value;
    }
}
