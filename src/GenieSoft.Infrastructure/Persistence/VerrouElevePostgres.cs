using GenieSoft.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence;

/// <summary>Verrou consultatif PostgreSQL par élève, libéré à la fin de la transaction (commit ou erreur).</summary>
public sealed class VerrouElevePostgres : IVerrouEleve
{
    private readonly GenieSoftDbContext _contexte;

    public VerrouElevePostgres(GenieSoftDbContext contexte) => _contexte = contexte;

    public async Task<T> ExecuterAsync<T>(Guid eleveId, Func<Task<T>> action, CancellationToken ct)
    {
        await using var transaction = await _contexte.Database.BeginTransactionAsync(ct);
        await _contexte.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({eleveId.ToString()}, 0))", ct);
        var resultat = await action();
        await transaction.CommitAsync(ct);
        return resultat;
    }
}
