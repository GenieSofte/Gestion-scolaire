using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture de la quarantaine locale, pour l'écran
/// Anomalies de synchronisation (RAPPORT.md §19, V2). Toujours locale : aucun
/// endpoint serveur n'existe ni n'a de raison d'exister pour ceci, l'Outbox
/// étant par nature une structure propre à chaque poste.</summary>
public interface IChangementsSortantsRepository
{
    Task<IReadOnlyList<ElementQuarantaineDto>> ObtenirEnQuarantaineAsync(CancellationToken ct);

    /// <summary>Travail 7c : remet ces saisies en quarantaine dans la file d'envoi ; le serveur les revérifie au prochain cycle.
    /// Renvoie le nombre réellement remis (une ligne déjà sortie de quarantaine est ignorée).</summary>
    Task<int> RenvoyerAsync(IReadOnlyCollection<System.Guid> ids, CancellationToken ct);

    /// <summary>Nombre de changements en attente du prochain cycle de
    /// synchronisation (RAPPORT.md §78) — voir le commentaire jumeau sur
    /// <see cref="GenieSoft.Client.Data.IChangementSortantRepository"/>.</summary>
    Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct);

    /// <summary>AUDIT Y11 : parmi eux, ceux d'un autre compte, qui attendent la reconnexion de leur auteur.</summary>
    Task<int> ObtenirNombreEnAttenteAutresComptesAsync(System.Guid utilisateurConnecte, CancellationToken ct);

    /// <summary>Travail 13b : date (UTC) du plus ancien changement encore en attente, ou null.</summary>
    Task<System.DateTime?> ObtenirPlusAncienEnAttenteAsync(CancellationToken ct) => Task.FromResult<System.DateTime?>(null);
}
