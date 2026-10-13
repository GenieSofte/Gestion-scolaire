using GenieSoft.Domain.Common;

namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Implémentée par les deux DbContext (GenieSoftDbContext côté serveur,
/// GenieSoftLocalDbContext côté client) — signale à HorodatageChampsInterceptor
/// EXACTEMENT quelles entités de la PROCHAINE sauvegarde viennent de recevoir
/// leurs horodatages par champ de FusionChampsHelper.CreerEtAppliquer/
/// AppliquerChangement (donc déjà corrects — celui de l'émetteur original,
/// pas celui du traitement local) : seules CES entités précises doivent être
/// exclues du réhorodatage, jamais la sauvegarde entière.
///
/// RAPPORT.md §83 (version corrigée après revue indépendante) : une première
/// version de ce correctif utilisait un simple drapeau booléen "une
/// application de changement distant est en cours", qui suspendait
/// l'horodatage pour TOUTE entité touchée dans la même sauvegarde — pas
/// seulement celle que FusionChampsHelper venait de traiter. Or
/// PousserChangementsHandler ajoute parfois, dans LA MÊME unité de travail,
/// une entité de journal entièrement NEUVE et sans rapport
/// (AjouterAuditPaiementOuRecuPousse crée un JournalAudit ; une fusion en
/// conflit crée un JournalConflit) — deux entités elles-mêmes listées dans
/// EntitesSynchronisables (donc transmises aux autres appareils). Le drapeau
/// global les privait à tort de tout horodatage (HorodatagesChamps restait
/// "{}"), que TirerChangementsHandler transmettait alors vide à quiconque
/// les tirait par la suite — perte de données silencieuse sur ces lignes
/// elles-mêmes, exactement la classe de bug que ce chantier corrige par
/// ailleurs. D'où ce remplacement par un ensemble précis d'entités plutôt
/// qu'un simple booléen.
/// </summary>
public interface IContexteSynchronisable
{
    /// <summary>Instance stable, jamais remplacée — l'appelant y ajoute chaque entité
    /// juste après l'avoir fait passer par FusionChampsHelper, puis la vide
    /// (Clear()) une fois la sauvegarde correspondante terminée.</summary>
    ISet<EntiteBase> EntitesSynchroniseesEnCours { get; }
}
