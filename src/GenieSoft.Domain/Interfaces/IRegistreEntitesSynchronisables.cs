using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Interfaces;

/// <summary>
/// Accès générique aux entités synchronisables (voir EntitesSynchronisables),
/// au seul usage du protocole de synchronisation — jamais un remplacement
/// des repositories forts typés (IEleveRepository, IUtilisateurRepository,
/// etc.), qui restent la voie normale pour le reste de l'application.
/// </summary>
public interface IRegistreEntitesSynchronisables
{
    Task<EntiteBase?> ObtenirParIdAsync(string nomTable, Guid id, CancellationToken ct);
    void Ajouter(EntiteBase entite);
}
