using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPaiementRepository
{
    Task<Paiement?> ObtenirParIdAsync(Guid id, Guid etablissementId, CancellationToken ct);
    Task<IReadOnlyList<Paiement>> ObtenirTousAsync(Guid etablissementId, CancellationToken ct);
    /// <summary>Somme des paiements valides d'un échéancier : non supprimés, et dont le reçu n'est pas annulé (Finances, Travail 1a).</summary>
    Task<decimal> SommeValideParEcheancierAsync(Guid echeancierId, Guid etablissementId, CancellationToken ct);

    /// <summary>Total déjà rendu à l'élève sur son crédit (Finances, Travail 1b).</summary>
    Task<decimal> SommeRembourseeParEleveAsync(Guid eleveId, Guid etablissementId, CancellationToken ct);
    void Ajouter(Paiement paiement);
}
