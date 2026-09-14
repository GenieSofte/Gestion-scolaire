using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfUtilisateurRepository : IUtilisateurRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfUtilisateurRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<Utilisateur?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.Utilisateurs.SingleOrDefaultAsync(u => u.Id == id && u.EtablissementId == etablissementId, ct);

    public Task<Utilisateur?> ObtenirParNomUtilisateurAsync(string nomUtilisateur, Guid etablissementId, CancellationToken ct) =>
        _contexte.Utilisateurs.SingleOrDefaultAsync(u => u.NomUtilisateur == nomUtilisateur && u.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<Utilisateur>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.Utilisateurs.Where(u => u.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(Utilisateur utilisateur) => _contexte.Utilisateurs.Add(utilisateur);
}
