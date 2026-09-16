namespace GenieSoft.Domain.Common;

/// <summary>
/// Marque une entité "système/établissement" : une ligne système
/// (Systeme=true, EtablissementId=null) est censée être partagée par tous
/// les établissements — c'est le cas de Permission/Role (étape 5), déjà
/// semés identiquement partout via HasData. En revanche, les 3 entités
/// hybrides introduites par ce sous-projet (StatutEleve, TypeFiliere,
/// StatutEnseignant) n'ont AUCUNE ligne système semée via HasData à ce
/// jour : la garantie "partagée partout" ne vaudra que si/quand une future
/// ligne système de cette famille est explicitement semée de la même
/// façon. Point de vigilance connu (non corrigé ici, à traiter par qui
/// conçoit le sous-projet 3 qui branche l'UI sur les dépôts locaux) : si
/// une ligne système est un jour créée pour une de ces 3 entités sans
/// HasData, aucune base SQLite cliente ne la recevra jamais (ni pull ni
/// seed local ne l'y déposent). Une ligne personnalisée (Systeme=false,
/// EtablissementId renseigné) appartient à UN établissement et doit être
/// synchronisée vers ses postes. Contrairement à EntiteEtablissement,
/// l'établissement est nullable ici — c'est le point de distinction
/// qu'EntiteEtablissementHelper résout pour JournalisationServeurInterceptor
/// et PousserChangementsHandler.
/// </summary>
public interface IEntiteHybrideEtablissement
{
    Guid? EtablissementId { get; }
}
