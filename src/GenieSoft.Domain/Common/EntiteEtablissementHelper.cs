using GenieSoft.Domain.Entities;

namespace GenieSoft.Domain.Common;

/// <summary>
/// Point d'accès unique pour résoudre l'établissement d'une entité, quelle
/// que soit sa famille — EntiteEtablissement (obligatoire),
/// IEntiteHybrideEtablissement (nullable, ligne système si null) ou
/// Etablissement lui-même (cas particulier, Tâche 7 : ni EntiteEtablissement
/// ni IEntiteHybrideEtablissement, l'entité EST l'établissement — son propre
/// Id est l'EtablissementId partout ailleurs dans le système). Utilisé
/// par JournalisationServeurInterceptor et PousserChangementsHandler pour
/// ne jamais dupliquer cette logique de résolution.
/// </summary>
public static class EntiteEtablissementHelper
{
    public static Guid? ObtenirEtablissementId(EntiteBase entite) => entite switch
    {
        Etablissement e => e.Id,
        EntiteEtablissement e => e.EtablissementId,
        IEntiteHybrideEtablissement h => h.EtablissementId,
        _ => null,
    };
}
