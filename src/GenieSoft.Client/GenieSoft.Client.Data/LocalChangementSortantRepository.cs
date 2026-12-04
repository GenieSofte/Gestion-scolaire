using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Lecture de l'Outbox local — voir <see cref="IChangementSortantRepository"/>.
/// Aucune méthode d'écriture ici : l'ajout/la mise à jour de
/// <see cref="ChangementSortant"/> relève d'<c>OutboxSaveChangesInterceptor</c>
/// et de <c>MoteurSynchronisation</c> (moteur de synchro), pas de ce
/// repository de lecture posé pour l'écran Anomalies de synchronisation.</summary>
public sealed class LocalChangementSortantRepository : IChangementSortantRepository
{
    private readonly GenieSoftLocalDbContext _contexte;

    public LocalChangementSortantRepository(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task<IReadOnlyList<ChangementSortant>> ObtenirEnQuarantaineAsync(CancellationToken ct) =>
        await _contexte.ChangementsSortants
            .Where(c => c.EnQuarantaine)
            .OrderByDescending(c => c.DateQuarantaine)
            .ToListAsync(ct);

    public Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct) =>
        _contexte.ChangementsSortants.CountAsync(c => !c.EstEnvoye && !c.EnQuarantaine, ct);

    public async Task<DateTime?> ObtenirPlusAncienEnAttenteAsync(CancellationToken ct) =>
        await _contexte.ChangementsSortants.Where(c => !c.EstEnvoye && !c.EnQuarantaine)
            .OrderBy(c => c.DateEnregistrement).Select(c => (DateTime?)c.DateEnregistrement).FirstOrDefaultAsync(ct);

    public Task<int> ObtenirNombreEnAttenteAutresComptesAsync(Guid utilisateurConnecte, CancellationToken ct) =>
        _contexte.ChangementsSortants.CountAsync(c => !c.EstEnvoye && !c.EnQuarantaine && c.AuteurId != null && c.AuteurId != utilisateurConnecte, ct);
}
