using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des reçus de paiement, portée aujourd'hui
/// par <see cref="ServiceRecus"/> (appel HTTP réel). L'annulation d'un reçu
/// relève des Paramètres financiers, hors périmètre de l'écran Finances
/// (Phase 2).</summary>
public interface IRecuRepository
{
    Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct);

    /// <summary>Travail 16 : annule tout le reçu (toutes ses lignes), motif et mot de passe exigés. Renvoie le numéro de l'avis d'annulation.</summary>
    Task<string> AnnulerRecuAsync(Guid recuId, string motif, string motDePasse, CancellationToken ct) =>
        throw new GenieSoft.Domain.Exceptions.DomainException("L'annulation d'un reçu n'est possible que sur un poste connecté à sa base locale.");
}
