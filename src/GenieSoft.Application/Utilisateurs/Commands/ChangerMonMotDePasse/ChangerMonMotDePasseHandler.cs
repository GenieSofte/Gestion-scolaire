using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;

public sealed class ChangerMonMotDePasseHandler : IRequestHandler<ChangerMonMotDePasseCommand, ChangerMonMotDePasseResult>
{
    // Mêmes paramètres que la connexion (AuthentifierUtilisateurHandler) : un mauvais ancien mot de passe compte comme un échec de connexion.
    private const int SeuilTentatives = GenieSoft.Domain.Regles.PolitiqueConnexion.SeuilTentatives;
    private static readonly TimeSpan DureeVerrouillage = GenieSoft.Domain.Regles.PolitiqueConnexion.DureeVerrouillage;

    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPermissionRepository _permissions;
    private readonly IRoleRepository _roles;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IUnitOfWork _uow;

    public ChangerMonMotDePasseHandler(
        IUtilisateurRepository utilisateurs, IPasswordHasher hasher, IDateTimeProvider horloge,
        IJournalAuditRepository journalAudit, IUtilisateurRoleRepository utilisateurRoles, IPermissionRepository permissions,
        IJwtTokenGenerator jwt, IUnitOfWork uow, IRoleRepository roles)
    {
        _roles = roles;
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _utilisateurRoles = utilisateurRoles;
        _permissions = permissions;
        _jwt = jwt;
        _uow = uow;
    }

    public async Task<ChangerMonMotDePasseResult> Handle(ChangerMonMotDePasseCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");

        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
            throw new CompteVerrouilleException(utilisateur.VerrouilleJusquA!.Value);

        if (!utilisateur.Actif)
            throw new CompteDesactiveException();

        if (!_hasher.Verifier(request.AncienMotDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, SeuilTentatives, DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new MotDePasseActuelIncorrectException();
        }

        if (request.NouveauMotDePasse == request.AncienMotDePasse)
            throw new ErreurValidationException(new[] { "Le nouveau mot de passe doit être différent de l'actuel." });

        utilisateur.ChangerMotDePasse(_hasher.Hacher(request.NouveauMotDePasse), maintenant);

        if (request.UtilisateurId != Guid.Empty)
        {
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, request.UtilisateurId, ActionsAudit.ChangementMotDePasse, maintenant,
                ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateur.Id));
        }

        await _uow.EnregistrerAsync(ct);

        var codes = await PermissionsUtilisateur.ObtenirCodesAsync(_utilisateurRoles, _permissions, _roles, utilisateur.Id, ct);
        return new ChangerMonMotDePasseResult(_jwt.GenererToken(utilisateur, codes));
    }
}
