namespace GenieSoft.Client.Data;

/// <summary>Lecture des éléments de l'Outbox local (<see cref="ChangementSortant"/>)
/// — <c>ChangementSortant</c> n'est pas une entité Domain (elle vit dans
/// <c>GenieSoft.Client.Data</c>, jamais synchronisée elle-même), donc cette
/// interface vit ici plutôt que dans <c>GenieSoft.Domain.Interfaces</c> comme
/// le reste des repositories Local qui, eux, miroitent un repository serveur.</summary>
public interface IChangementSortantRepository
{
    /// <summary>Les changements passés en quarantaine (rejetés
    /// <c>maxTentatives</c> fois par le serveur, plus renvoyés
    /// automatiquement) — voir <see cref="ChangementSortant.EnregistrerRejet"/>.
    /// Triés du plus récent au plus ancien.</summary>
    Task<IReadOnlyList<ChangementSortant>> ObtenirEnQuarantaineAsync(CancellationToken ct);

    /// <summary>Nombre de changements encore dans l'Outbox, en attente du
    /// prochain cycle de synchronisation — ni déjà envoyés, ni en quarantaine
    /// (RAPPORT.md §78, indicateur du pied de sidebar). Un simple COUNT, pas
    /// une projection complète : ce nombre est affiché à chaque navigation
    /// (AppShell recréé à chaque fois), il doit rester bon marché.</summary>
    Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct);

    /// <summary>AUDIT Y11 : parmi eux, ceux d'un autre compte, qui attendent la reconnexion de leur auteur.</summary>
    Task<int> ObtenirNombreEnAttenteAutresComptesAsync(Guid utilisateurConnecte, CancellationToken ct);

    /// <summary>Travail 13b : date (UTC) du plus ancien changement encore en attente, ou null.</summary>
    Task<DateTime?> ObtenirPlusAncienEnAttenteAsync(CancellationToken ct) => Task.FromResult<DateTime?>(null);
}
