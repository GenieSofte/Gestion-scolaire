using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Interfaces;

public interface IPlageMatriculeRepository
{
    /// <summary>Dernier numéro déjà réservé pour ce compteur, ou null si aucune plage n'a encore été attribuée.</summary>
    Task<long?> DernierNumeroAsync(Guid etablissementId, string cle, CancellationToken ct);

    /// <summary>La plage déjà attribuée pour cette demande, ou null.</summary>
    Task<PlageMatricule?> ObtenirParDemandeAsync(Guid etablissementId, Guid demandeId, CancellationToken ct);

    void Ajouter(PlageMatricule plage);
}
