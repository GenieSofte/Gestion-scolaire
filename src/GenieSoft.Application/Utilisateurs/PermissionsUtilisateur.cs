using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Application.Utilisateurs;

/// <summary>Codes de permission d'un utilisateur (union de ses rôles), tels qu'ils sont inscrits dans son jeton — un seul calcul pour la
/// connexion et pour le jeton renouvelé après un changement de mot de passe.</summary>
public static class PermissionsUtilisateur
{
    public static async Task<IReadOnlyList<string>> ObtenirCodesAsync(
        IUtilisateurRoleRepository utilisateurRoles, IPermissionRepository permissions, Guid utilisateurId, CancellationToken ct)
    {
        var rolesUtilisateur = await utilisateurRoles.ObtenirParUtilisateurAsync(utilisateurId, ct);
        var roleIds = rolesUtilisateur.Select(r => r.RoleId).Distinct().ToList();
        var permissionsAccordees = await permissions.ObtenirParRolesAsync(roleIds, ct);
        return permissionsAccordees.Select(p => p.Code).Distinct().ToList();
    }
}
