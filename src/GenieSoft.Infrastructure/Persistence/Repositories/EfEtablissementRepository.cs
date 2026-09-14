using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfEtablissementRepository : IEtablissementRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfEtablissementRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Etablissement?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.Etablissements.SingleOrDefaultAsync(e => e.Id == id, ct);

    public void Ajouter(Etablissement etablissement) => _contexte.Etablissements.Add(etablissement);
}
