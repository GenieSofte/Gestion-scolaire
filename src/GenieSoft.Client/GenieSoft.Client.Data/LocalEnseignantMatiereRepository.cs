using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) d'EfEnseignantMatiereRepository (Infrastructure) — même contrat, même comportement.</summary>
public sealed class LocalEnseignantMatiereRepository : IEnseignantMatiereRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalEnseignantMatiereRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<EnseignantMatiere>> ObtenirParEnseignantAsync(Guid enseignantId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.EnseignantsMatieres
            .Where(em => em.EnseignantId == enseignantId && em.EtablissementId == etablissementId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EnseignantMatiere>> ObtenirToutesAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.EnseignantsMatieres.Where(em => em.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(EnseignantMatiere enseignantMatiere) => _contexte.EnseignantsMatieres.Add(enseignantMatiere);

    public void Supprimer(EnseignantMatiere enseignantMatiere) => _contexte.EnseignantsMatieres.Remove(enseignantMatiere);
}
