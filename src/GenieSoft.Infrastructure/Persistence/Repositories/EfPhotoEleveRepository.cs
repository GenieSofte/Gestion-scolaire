using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfPhotoEleveRepository : IPhotosElevesRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfPhotoEleveRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<bool> ExisteAutreActiveAsync(Guid etablissementId, Guid eleveId, Guid photoId, CancellationToken ct) =>
        _contexte.PhotosEleves.AnyAsync(p => p.EtablissementId == etablissementId && p.EleveId == eleveId && p.Id != photoId && !p.EstSupprime, ct);
}
