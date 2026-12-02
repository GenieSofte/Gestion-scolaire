using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfRemboursementRepository : IRemboursementRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfRemboursementRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<bool> NumeroExisteAsync(string numeroPiece, Guid etablissementId, CancellationToken ct) =>
        _contexte.Remboursements.AnyAsync(r => r.EtablissementId == etablissementId && r.NumeroPiece == numeroPiece, ct);

    public void Ajouter(Remboursement remboursement) => _contexte.Remboursements.Add(remboursement);
}
