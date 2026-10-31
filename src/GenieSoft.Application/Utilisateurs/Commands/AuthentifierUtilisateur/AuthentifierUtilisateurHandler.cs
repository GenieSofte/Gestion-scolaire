using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;

public sealed class AuthentifierUtilisateurHandler : IRequestHandler<AuthentifierUtilisateurCommand, AuthentifierUtilisateurResult>
{
    private const int SeuilTentatives = GenieSoft.Domain.Regles.PolitiqueConnexion.SeuilTentatives;
    private static readonly TimeSpan DureeVerrouillage = GenieSoft.Domain.Regles.PolitiqueConnexion.DureeVerrouillage;

    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPermissionRepository _permissions;
    private readonly IRoleRepository _roles;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;
    private readonly IEtablissementRepository _etablissements;
    private readonly ICompteurEchecsConnexion? _compteurEchecs;
    private readonly IJournalAuditRepository? _journalAudit;

    public AuthentifierUtilisateurHandler(
        IUtilisateurRepository utilisateurs,
        IUtilisateurRoleRepository utilisateurRoles,
        IPermissionRepository permissions,
        IRoleRepository roles,
        IPasswordHasher hasher,
        IJwtTokenGenerator jwt,
        IDateTimeProvider horloge,
        IUnitOfWork uow,
        IEtablissementRepository etablissements,
        ICompteurEchecsConnexion? compteurEchecs = null,
        IJournalAuditRepository? journalAudit = null)
    {
        _journalAudit = journalAudit;
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _permissions = permissions;
        _roles = roles;
        _hasher = hasher;
        _jwt = jwt;
        _horloge = horloge;
        _uow = uow;
        _etablissements = etablissements;
        _compteurEchecs = compteurEchecs;
    }

    public async Task<AuthentifierUtilisateurResult> Handle(AuthentifierUtilisateurCommand request, CancellationToken ct)
    {
        // Inconnu, verrouillé ou mauvais mot de passe : une seule et même réponse. Désactivé et suspendu ne sont dits qu'au
        // détenteur du bon mot de passe. Tout autre ordre permet de savoir quels comptes existent, ou de tester un mot de passe
        // pendant le verrouillage.
        var utilisateur = await _utilisateurs.ObtenirParNomUtilisateurAsync(request.NomUtilisateur, request.EtablissementId, ct);
        if (utilisateur is null)
        {
            // Même coût qu'une vraie vérification : la durée de la réponse ne doit pas trahir un identifiant inconnu.
            _ = _hasher.Hacher(request.MotDePasse);
            throw new IdentifiantsInvalidesException();
        }

        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
        {
            // AUDIT Z14 : même coût qu'une vraie vérification, sinon la réponse rapide trahit un compte verrouillé.
            _ = _hasher.Verifier(request.MotDePasse, utilisateur.MotDePasseHash);
            await TracerAsync(utilisateur, ActionsAudit.TentativeCompteVerrouille, maintenant, ct);
            throw new IdentifiantsInvalidesException();
        }

        if (!_hasher.Verifier(request.MotDePasse, utilisateur.MotDePasseHash))
        {
            if (_compteurEchecs is not null)
            {
                await _compteurEchecs.EnregistrerEchecAsync(utilisateur.Id, maintenant, SeuilTentatives, DureeVerrouillage, ct);
                await TracerAsync(utilisateur, ActionsAudit.EchecConnexion, maintenant, ct);
            }
            else
            {
                utilisateur.EnregistrerEchecConnexion(maintenant, SeuilTentatives, DureeVerrouillage);
                AjouterTrace(utilisateur, ActionsAudit.EchecConnexion, maintenant);
                await _uow.EnregistrerAsync(ct);
            }
            throw new IdentifiantsInvalidesException();
        }

        if (!utilisateur.Actif)
            throw new CompteDesactiveException();

        if (utilisateur.MotDePasseTemporaireExpire(maintenant))
            throw new MotDePasseTemporaireExpireException();

        var etablissement = await _etablissements.ObtenirParIdAsync(utilisateur.EtablissementId, ct);
        if (etablissement is { EstSuspendu: true })
            throw new EtablissementSuspenduException(etablissement.MotifSuspension ?? "motif non précisé");

        utilisateur.EnregistrerConnexionReussie(maintenant);
        AjouterTrace(utilisateur, ActionsAudit.Connexion, maintenant);
        await _uow.EnregistrerAsync(ct);

        var rolesUtilisateur = await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateur.Id, ct);
        var codes = await PermissionsUtilisateur.ObtenirCodesAsync(_utilisateurRoles, _permissions, _roles, utilisateur.Id, ct);

        var token = _jwt.GenererToken(utilisateur, codes);

        // Rôle principal affiché côté client (badge du pied de sidebar,
        // RAPPORT.md) — même motif que ObtenirUtilisateursHandler (RoleNom) :
        // le rôle marqué RolePrincipal s'il y en a un, sinon le premier
        // rôle attribué, sinon aucun rôle affiché.
        var rolePrincipal = rolesUtilisateur.FirstOrDefault(r => r.RolePrincipal) ?? rolesUtilisateur.FirstOrDefault();
        var roleNom = rolePrincipal is not null ? (await _roles.ObtenirParIdAsync(rolePrincipal.RoleId, ct))?.Nom : null;

        return new AuthentifierUtilisateurResult(token, utilisateur.Id, utilisateur.NomComplet, codes, utilisateur.DoitChangerMotDePasse, roleNom,
            utilisateur.ReinitialiseParSupportLe,
            await PermissionsUtilisateur.EstEnseignantAsync(_roles, rolesUtilisateur.Select(r => r.RoleId), ct));
    }

    /// <summary>AUDIT Z5 : connexions, échecs et tentatives sur un compte verrouillé, dans le journal d'audit de l'école.</summary>
    private void AjouterTrace(Utilisateur utilisateur, string action, DateTime maintenant) =>
        _journalAudit?.Ajouter(new Domain.Entities.JournalAudit(
            utilisateur.EtablissementId, utilisateur.Id, action, maintenant, ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateur.Id));

    private async Task TracerAsync(Utilisateur utilisateur, string action, DateTime maintenant, CancellationToken ct)
    {
        if (_journalAudit is null) return;
        AjouterTrace(utilisateur, action, maintenant);
        await _uow.EnregistrerAsync(ct);
    }
}
