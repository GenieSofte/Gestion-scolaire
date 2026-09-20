using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfStatutEnseignantRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalStatutEnseignantRepository : IStatutEnseignantRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalStatutEnseignantRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public Task<StatutEnseignant?> ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        _contexte.StatutsEnseignants.SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<StatutEnseignant>> ObtenirTousAsync(Guid? etablissementId, CancellationToken ct) =>
        await _contexte.StatutsEnseignants.Where(s => s.EtablissementId == null || s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(StatutEnseignant statutEnseignant) => _contexte.StatutsEnseignants.Add(statutEnseignant);
}
