using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;

public sealed class AuthentifierUtilisateurHandler : IRequestHandler<AuthentifierUtilisateurCommand, AuthentifierUtilisateurResult>
{
    private const int SeuilTentatives = 5;
    private static readonly TimeSpan DureeVerrouillage = TimeSpan.FromMinutes(15);

    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPermissionRepository _permissions;
    private readonly IRoleRepository _roles;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;
    private readonly IEtablissementRepository _etablissements;

    public AuthentifierUtilisateurHandler(
        IUtilisateurRepository utilisateurs,
        IUtilisateurRoleRepository utilisateurRoles,
        IPermissionRepository permissions,
        IRoleRepository roles,
        IPasswordHasher hasher,
        IJwtTokenGenerator jwt,
        IDateTimeProvider horloge,
        IUnitOfWork uow,
        IEtablissementRepository etablissements)
    {
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _permissions = permissions;
        _roles = roles;
        _hasher = hasher;
        _jwt = jwt;
        _horloge = horloge;
        _uow = uow;
        _etablissements = etablissements;
    }

    public async Task<AuthentifierUtilisateurResult> Handle(AuthentifierUtilisateurCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParNomUtilisateurAsync(request.NomUtilisateur, request.EtablissementId, ct)
            ?? throw new IdentifiantsInvalidesException();

        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
            throw new CompteVerrouilleException(utilisateur.VerrouilleJusquA!.Value);

        if (!utilisateur.Actif)
            throw new CompteDesactiveException();

        var etablissement = await _etablissements.ObtenirParIdAsync(utilisateur.EtablissementId, ct);
        if (etablissement is { EstSuspendu: true })
            throw new EtablissementSuspenduException(etablissement.MotifSuspension ?? "motif non précisé");

        if (!_hasher.Verifier(request.MotDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, SeuilTentatives, DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new IdentifiantsInvalidesException();
        }

        utilisateur.EnregistrerConnexionReussie(maintenant);
        await _uow.EnregistrerAsync(ct);

        var rolesUtilisateur = await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateur.Id, ct);
        var roleIds = rolesUtilisateur.Select(r => r.RoleId).Distinct().ToList();
        var permissions = await _permissions.ObtenirParRolesAsync(roleIds, ct);
        var codes = permissions.Select(p => p.Code).Distinct().ToList();

        var token = _jwt.GenererToken(utilisateur, codes);

        // Rôle principal affiché côté client (badge du pied de sidebar,
        // RAPPORT.md) — même motif que ObtenirUtilisateursHandler (RoleNom) :
        // le rôle marqué RolePrincipal s'il y en a un, sinon le premier
        // rôle attribué, sinon aucun rôle affiché.
        var rolePrincipal = rolesUtilisateur.FirstOrDefault(r => r.RolePrincipal) ?? rolesUtilisateur.FirstOrDefault();
        var roleNom = rolePrincipal is not null ? (await _roles.ObtenirParIdAsync(rolePrincipal.RoleId, ct))?.Nom : null;

        return new AuthentifierUtilisateurResult(token, utilisateur.Id, utilisateur.NomComplet, codes, utilisateur.DoitChangerMotDePasse, roleNom);
    }
}
