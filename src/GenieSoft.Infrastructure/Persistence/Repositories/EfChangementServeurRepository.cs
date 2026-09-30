using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence.Repositories;

public sealed class EfChangementServeurRepository : IChangementServeurRepository
{
    private readonly GenieSoftDbContext _contexte;

    public EfChangementServeurRepository(GenieSoftDbContext contexte) => _contexte = contexte;

    public void Ajouter(ChangementServeur changement) => _contexte.ChangementsServeur.Add(changement);

    public Task<bool> ExisteAvecIdChangementClientAsync(Guid etablissementId, Guid idChangementClient, CancellationToken ct) =>
        _contexte.ChangementsServeur.AnyAsync(
            c => c.EtablissementId == etablissementId && c.IdChangementClient == idChangementClient, ct);

    public async Task<IReadOnlyList<ChangementServeur>> ObtenirDepuisAsync(Guid etablissementId, long curseur, int tailleMax, CancellationToken ct) =>
        await _contexte.ChangementsServeur
            .Where(c => c.EtablissementId == etablissementId && c.NumeroSequence > curseur)
            .OrderBy(c => c.NumeroSequence)
            .Take(tailleMax)
            .ToListAsync(ct);
}
