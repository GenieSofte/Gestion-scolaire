using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCodeRattachementRepository : ICodeRattachementRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfCodeRattachementRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<CodeRattachementEtablissement?> ObtenirParCodeAsync(string code, CancellationToken ct) =>
        _contexte.CodesRattachement.SingleOrDefaultAsync(c => c.Code == code, ct);

    public void Ajouter(CodeRattachementEtablissement code) => _contexte.CodesRattachement.Add(code);
}
