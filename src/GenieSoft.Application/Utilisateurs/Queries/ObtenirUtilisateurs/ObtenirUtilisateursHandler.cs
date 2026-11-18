using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;

public sealed class ObtenirUtilisateursHandler : IRequestHandler<ObtenirUtilisateursQuery, IReadOnlyList<UtilisateurResumeDto>>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IRoleRepository _roles;

    public ObtenirUtilisateursHandler(IUtilisateurRepository utilisateurs, IUtilisateurRoleRepository utilisateurRoles, IRoleRepository roles)
    {
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _roles = roles;
    }

    public async Task<IReadOnlyList<UtilisateurResumeDto>> Handle(ObtenirUtilisateursQuery request, CancellationToken ct)
    {
        var utilisateurs = await _utilisateurs.ObtenirTousAsync(request.EtablissementId, ct);
        var roles = await _roles.ObtenirDisponiblesAsync(request.EtablissementId, ct);
        var nomsRoles = roles.ToDictionary(r => r.Id, r => r.Nom);

        var resultats = new List<UtilisateurResumeDto>();
        foreach (var u in utilisateurs)
        {
            var rolesUtilisateur = await _utilisateurRoles.ObtenirParUtilisateurAsync(u.Id, ct);
            var rolePrincipal = rolesUtilisateur.FirstOrDefault(r => r.RolePrincipal) ?? rolesUtilisateur.FirstOrDefault();
            var roleId = rolePrincipal?.RoleId;
            var roleNom = roleId is { } id && nomsRoles.TryGetValue(id, out var nom) ? nom : null;

            resultats.Add(new UtilisateurResumeDto(
                u.Id, u.NomUtilisateur, u.NomComplet, u.Actif,
                u.Telephone, u.Email, u.DerniereConnexion, u.TentativesEchec, u.VerrouilleJusquA,
                roleId, roleNom, u.EstAdministrateurPrincipal));
        }

        return resultats;
    }
}
