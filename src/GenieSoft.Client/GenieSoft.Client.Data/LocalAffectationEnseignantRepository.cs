using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfAffectationEnseignantRepository (Infrastructure) —
/// même contrat, même comportement.</summary>
public sealed class LocalAffectationEnseignantRepository : IAffectationEnseignantRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalAffectationEnseignantRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<AffectationEnseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.AffectationsEnseignants.SingleOrDefaultAsync(a => a.Id == id && a.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<AffectationEnseignant>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.AffectationsEnseignants.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(AffectationEnseignant affectationEnseignant) => _contexte.AffectationsEnseignants.Add(affectationEnseignant);
}
