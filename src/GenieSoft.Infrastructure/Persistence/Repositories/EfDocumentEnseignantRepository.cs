using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfDocumentEnseignantRepository : IDocumentEnseignantRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfDocumentEnseignantRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public Task<DocumentEnseignant?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct) =>
        _contexte.DocumentsEnseignant.SingleOrDefaultAsync(d => d.Id == id && d.EtablissementId == etablissementId, ct);

    public Task<DocumentEnseignant?> ObtenirParTypeAsync(Guid enseignantId, string type, Guid etablissementId, CancellationToken ct) =>
        _contexte.DocumentsEnseignant.SingleOrDefaultAsync(
            d => d.EnseignantId == enseignantId && d.Type == type && d.EtablissementId == etablissementId, ct);

    public async Task<IReadOnlyList<DocumentEnseignant>> ObtenirParEnseignantAsync(Guid enseignantId, Guid etablissementId, CancellationToken ct) =>
        await _contexte.DocumentsEnseignant
            .Where(d => d.EnseignantId == enseignantId && d.EtablissementId == etablissementId)
            .ToListAsync(ct);

    public async Task<long> TailleTotaleAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.DocumentsEnseignant.Where(d => d.EtablissementId == etablissementId).SumAsync(d => (long?)d.Taille, ct) ?? 0;

    public void Ajouter(DocumentEnseignant document) => _contexte.DocumentsEnseignant.Add(document);

    public void Supprimer(DocumentEnseignant document) => _contexte.DocumentsEnseignant.Remove(document);
}
