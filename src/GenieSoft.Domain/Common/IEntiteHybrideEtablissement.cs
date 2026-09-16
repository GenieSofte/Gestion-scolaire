namespace GenieSoft.Domain.Common;

/// <summary>
/// Marque une entité "système/établissement" : une ligne système
/// (Systeme=true, EtablissementId=null) est partagée par tous les
/// établissements (comme Permission/Role de l'étape 5, déjà semés
/// identiquement partout via HasData) ; une ligne personnalisée
/// (Systeme=false, EtablissementId renseigné) appartient à UN
/// établissement et doit être synchronisée vers ses postes. Contrairement à
/// EntiteEtablissement, l'établissement est nullable ici — c'est le point
/// de distinction qu'EntiteEtablissementHelper résout pour
/// JournalisationServeurInterceptor et PousserChangementsHandler.
/// </summary>
public interface IEntiteHybrideEtablissement
{
    Guid? EtablissementId { get; }
}
