using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Miroir local (SQLite) du repository serveur de SyntheseFinanciereEleve — même contrat, lecture seule côté client (l'entité est calculée serveur, jamais créée par un écran).</summary>
public sealed class LocalSyntheseFinanciereEleveRepository : ISyntheseFinanciereEleveRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalSyntheseFinanciereEleveRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<SyntheseFinanciereEleve>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct) =>
        await _contexte.SynthesesFinancieresEleve.Where(s => s.EtablissementId == etablissementId).ToListAsync(ct);

    public void Ajouter(SyntheseFinanciereEleve syntheseFinanciereEleve) => _contexte.SynthesesFinancieresEleve.Add(syntheseFinanciereEleve);
}
