using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfCarteScolaireRepository : ICartesScolairesRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfCarteScolaireRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<bool> ExisteAutreCarteValableAsync(Guid etablissementId, Guid eleveId, Guid anneeScolaireId, Guid carteId, CancellationToken ct) =>
        _contexte.CartesScolaires.AnyAsync(c => c.EtablissementId == etablissementId && c.EleveId == eleveId
            && c.AnneeScolaireId == anneeScolaireId && c.Id != carteId && !c.EstSupprime && c.Statut == StatutCarteScolaire.Valable, ct);

    public Task<bool> ExisteNumeroAsync(Guid etablissementId, string numero, Guid carteId, CancellationToken ct) =>
        _contexte.CartesScolaires.AnyAsync(c => c.EtablissementId == etablissementId && c.Id != carteId && c.Numero == numero, ct);
}
