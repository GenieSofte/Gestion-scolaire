namespace GenieSoft.Domain.Common;

/// <summary>
/// Point d'accès unique pour résoudre l'établissement d'une entité, quelle
/// que soit sa famille — EntiteEtablissement (obligatoire) ou
/// IEntiteHybrideEtablissement (nullable, ligne système si null). Utilisé
/// par JournalisationServeurInterceptor et PousserChangementsHandler pour
/// ne jamais dupliquer cette logique de résolution.
/// </summary>
public static class EntiteEtablissementHelper
{
    public static Guid? ObtenirEtablissementId(EntiteBase entite) => entite switch
    {
        EntiteEtablissement e => e.EtablissementId,
        IEntiteHybrideEtablissement h => h.EtablissementId,
        _ => null,
    };
}
