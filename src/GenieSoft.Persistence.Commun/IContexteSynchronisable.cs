namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Implémentée par les deux DbContext (GenieSoftDbContext côté serveur,
/// GenieSoftLocalDbContext côté client) — signale à HorodatageChampsInterceptor
/// qu'une sauvegarde en cours matérialise un changement REÇU par synchronisation
/// (FusionChampsHelper.CreerEtAppliquer/AppliquerChangement a déjà posé, juste
/// avant, l'horodatage correct — celui de l'émetteur original — pour chaque
/// champ qu'il a touché).
///
/// RAPPORT.md §83 : sans ce signal, HorodatageChampsInterceptor réhorodatait
/// SANS CONDITION tout champ d'une entité à l'état Added (toute création reçue
/// par synchronisation EST Added du point de vue du DbContext qui la matérialise,
/// qu'elle soit vraiment neuve ou qu'elle existe déjà ailleurs depuis longtemps)
/// avec l'heure de TRAITEMENT locale/serveur — écrasant l'horodatage d'origine
/// que FusionChampsHelper venait de poser. Cette heure de traitement peut être
/// postérieure à une vraie modification faite entre-temps ailleurs (ex. un
/// paiement enregistré côté client entre l'envoi d'une création et le moment où
/// le serveur la traite réellement) : au prochain tirage, cette création rejouée
/// avec son horodatage artificiellement récent l'emportait alors à tort sur la
/// vraie modification plus ancienne en apparence — perte de données silencieuse,
/// jamais un conflit détecté (TirerChangementsHandler relit l'horodatage ACTUEL
/// de l'entité à chaque tirage, pas un instantané figé au moment du changement :
/// l'écrasement, une fois posé, se propage à tout appareil qui tire ce même
/// changement par la suite, pas seulement celui d'origine).
/// </summary>
public interface IContexteSynchronisable
{
    bool ApplicationDistanteEnCours { get; set; }
}
