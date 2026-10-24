using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;

/// <summary>Un utilisateur n'a qu'un seul rôle principal à la fois (cohérent avec la ComboBox "Rôle"
/// de l'écran Client, pas 10 cases à cocher) : toute UtilisateurRole déjà attribuée à cet utilisateur
/// est retirée avant d'ajouter la nouvelle — jamais un cumul silencieux de rôles.</summary>
public sealed class AssignerRoleUtilisateurHandler : IRequestHandler<AssignerRoleUtilisateurCommand, Unit>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IRoleRepository _roles;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public AssignerRoleUtilisateurHandler(
        IUtilisateurRepository utilisateurs, IRoleRepository roles, IUtilisateurRoleRepository utilisateurRoles, IDateTimeProvider horloge, IUnitOfWork uow)
    {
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

        var role = await _roles.ObtenirParIdAsync(request.RoleId, ct);
        if (role is null || (!role.Systeme && role.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("rôle");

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
