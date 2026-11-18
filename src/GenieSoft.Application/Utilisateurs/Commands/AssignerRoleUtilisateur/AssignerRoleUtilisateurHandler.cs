using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

using GenieSoft.Application.Utilisateurs;

namespace GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;

/// <summary>Un utilisateur n'a qu'un seul rôle principal à la fois (cohérent avec la ComboBox "Rôle"
/// de l'écran Client, pas 10 cases à cocher) : toute UtilisateurRole déjà attribuée à cet utilisateur
/// est retirée avant d'ajouter la nouvelle — jamais un cumul silencieux de rôles.</summary>
public sealed class AssignerRoleUtilisateurHandler : IRequestHandler<AssignerRoleUtilisateurCommand, Unit>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IRoleRepository _roles;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IEnseignantRepository _enseignants;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public AssignerRoleUtilisateurHandler(
        IUtilisateurRepository utilisateurs, IRoleRepository roles, IUtilisateurRoleRepository utilisateurRoles, IDateTimeProvider horloge, IUnitOfWork uow,
        IEnseignantRepository enseignants)
    {
        _enseignants = enseignants;
        _utilisateurs = utilisateurs;
        _roles = roles;
        _utilisateurRoles = utilisateurRoles;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(AssignerRoleUtilisateurCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurId, request.EtablissementId, ct);
        if (utilisateur is null)
            throw new RessourceReferenceeIntrouvableException("utilisateur");
        ProtectionAdministrateurPrincipal.VerifierRoleOuStatut(utilisateur, request.AttribuePar);

        var role = await _roles.ObtenirParIdAsync(request.RoleId, ct);
        if (role is null || (!role.Systeme && role.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("rôle");

        // RAPPORT.md §143 : un compte ne passe au rôle Enseignant que s'il est déjà lié à une fiche enseignant.
        if (role.Code == PerimetreEnseignant.CodeRole
            && await _enseignants.ObtenirParUtilisateurAsync(request.UtilisateurId, request.EtablissementId, ct) is null)
            throw new DomainException("Ce compte n'est lié à aucune fiche enseignant : créez plutôt l'accès depuis la fiche de l'enseignant.");

        var rolesExistants = await _utilisateurRoles.ObtenirParUtilisateurAsync(request.UtilisateurId, ct);
        foreach (var roleExistant in rolesExistants)
            _utilisateurRoles.Retirer(roleExistant);

        _utilisateurRoles.Ajouter(new UtilisateurRole(request.EtablissementId, request.UtilisateurId, request.RoleId, rolePrincipal: true, request.AttribuePar));

        // Les permissions voyagent dans le jeton : sans ce renouvellement, l'ancien rôle restait actif jusqu'à l'expiration du jeton.
        utilisateur.RenouvelerTamponSecurite(_horloge.Maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
