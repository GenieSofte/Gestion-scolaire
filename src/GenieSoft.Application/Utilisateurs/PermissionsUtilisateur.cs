using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Application.Utilisateurs;

/// <summary>Codes de permission d'un utilisateur (union de ses rôles), tels qu'ils sont inscrits dans son jeton — un seul calcul pour la
/// connexion et pour le jeton renouvelé après un changement de mot de passe. Pour un enseignant, les permissions qui ne lui reviennent pas
/// sont retirées (<see cref="PerimetreEnseignant.PermissionsRetirees"/>, RAPPORT.md §143).</summary>
public static class PermissionsUtilisateur
{
    public static async Task<IReadOnlyList<string>> ObtenirCodesAsync(
        IUtilisateurRoleRepository utilisateurRoles, IPermissionRepository permissions, IRoleRepository roles, Guid utilisateurId, CancellationToken ct)
    {
        var rolesUtilisateur = await utilisateurRoles.ObtenirParUtilisateurAsync(utilisateurId, ct);
        var roleIds = rolesUtilisateur.Select(r => r.RoleId).Distinct().ToList();
        var permissionsAccordees = await permissions.ObtenirParRolesAsync(roleIds, ct);
        var codes = permissionsAccordees.Select(p => p.Code).Distinct();
        return PerimetreEnseignant.PermissionsEffectives(codes, await EstEnseignantAsync(roles, roleIds, ct));
    }

    /// <summary>Vrai si l'un des rôles de l'utilisateur est le rôle système Enseignant.</summary>
    public static async Task<bool> EstEnseignantAsync(IRoleRepository roles, IEnumerable<Guid> roleIds, CancellationToken ct)
    {
        foreach (var roleId in roleIds)
        {
            if ((await roles.ObtenirParIdAsync(roleId, ct))?.Code == PerimetreEnseignant.CodeRole)
                return true;
        }

        return false;
    }
}
