using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfInscriptionRepository : IInscriptionRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfInscriptionRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Inscription?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Inscriptions.SingleOrDefaultAsync(i => i.Id == id && i.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Inscription>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Inscriptions.Where(i => i.EtablissementId == etablissementId).ToListAsync(ct);

    public Task<bool> ExisteInscriptionPourAnneeAsync(Guid eleveId, Guid anneeScolaireId, Guid etablissementId, CancellationToken ct) =>
        _contexte.Inscriptions.AnyAsync(i => i.EleveId == eleveId && i.AnneeScolaireId == anneeScolaireId && i.EtablissementId == etablissementId, ct);

    public void Ajouter(Inscription inscription) => _contexte.Inscriptions.Add(inscription);
}
