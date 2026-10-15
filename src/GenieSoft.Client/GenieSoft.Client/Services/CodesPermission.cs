namespace GenieSoft.Client.Services;

/// <summary>Codes de permission (« module.action ») que le CLIENT contrôle lui-même avant d'agir —
/// jusqu'ici aucun écran ne lisait <see cref="SessionUtilisateur.Permissions"/> (RAPPORT.md §93, S2) :
/// seul le serveur refusait, et seulement quand la modification lui parvenait. Mêmes codes que ceux
/// posés par <c>[RequierPermission]</c> côté Api, attribués au seul rôle Administrateur à ce jour.</summary>
public static class CodesPermission
{
    public const string EtablissementModifier = "etablissement.modifier";
    public const string EtablissementCycleCreer = "etablissement_cycle.creer";
    public const string EtablissementTypeEnseignementCreer = "etablissement_type_enseignement.creer";
}
