using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfVisuelOfficielRepository : IVisuelsOfficielsRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfVisuelOfficielRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<bool> ExisteAutreActifAsync(Guid etablissementId, TypeVisuelOfficiel type, Guid visuelId, CancellationToken ct) =>
        _contexte.VisuelsOfficiels.AnyAsync(v => v.EtablissementId == etablissementId && v.Type == type && v.Id != visuelId && !v.EstSupprime, ct);
}
