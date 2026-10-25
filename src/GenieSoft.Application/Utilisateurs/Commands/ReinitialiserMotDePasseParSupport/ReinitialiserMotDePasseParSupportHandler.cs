using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasseParSupport;

public sealed class ReinitialiserMotDePasseParSupportHandler
    : IRequestHandler<ReinitialiserMotDePasseParSupportCommand, ReinitialiserMotDePasseParSupportResult>
{
    /// <summary>Seuls les administrateurs passent par le support : les autres comptes sont réinitialisés par leur administrateur.</summary>
    private const string CodeRoleAdministrateur = "ADMINISTRATEUR";

    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IRoleRepository _roles;
    private readonly IPasswordHasher _hasher;
    private readonly IGenerateurMotDePasse _generateur;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public ReinitialiserMotDePasseParSupportHandler(
        IUtilisateurRepository utilisateurs, IUtilisateurRoleRepository utilisateurRoles, IRoleRepository roles, IPasswordHasher hasher,
        IGenerateurMotDePasse generateur, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _roles = roles;
        _hasher = hasher;
        _generateur = generateur;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<ReinitialiserMotDePasseParSupportResult> Handle(ReinitialiserMotDePasseParSupportCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");

        if (!await EstAdministrateurAsync(utilisateur.Id, ct))
            throw new ErreurValidationException(["Seul le mot de passe d'un administrateur se réinitialise depuis le support : les autres comptes passent par l'administrateur de l'établissement."]);

        var maintenant = _horloge.Maintenant;
        var motDePasseTemporaire = _generateur.Generer();
        utilisateur.ReinitialiserMotDePasseParSupport(_hasher.Hacher(motDePasseTemporaire), maintenant);

        // Rien n'est discret : l'établissement lit cette ligne dans son journal, et ne peut pas l'effacer.
        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, utilisateur.Id, ActionsAudit.ReinitialisationParSupport, maintenant,
            ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateur.Id, null,
            JsonSerializer.Serialize(new Dictionary<string, string> { ["Par"] = $"Support GénieSchool ({request.Operateur})", ["Motif"] = request.Motif.Trim() })));

        await _uow.EnregistrerAsync(ct);

        return new ReinitialiserMotDePasseParSupportResult(
            motDePasseTemporaire, utilisateur.MotDePasseTemporaireExpireLe!.Value, utilisateur.NomUtilisateur, utilisateur.NomComplet);
    }

    private async Task<bool> EstAdministrateurAsync(Guid utilisateurId, CancellationToken ct)
    {
        foreach (var attribution in await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateurId, ct))
        {
            if (await _roles.ObtenirParIdAsync(attribution.RoleId, ct) is { Systeme: true, Code: CodeRoleAdministrateur })
                return true;
        }

        return false;
    }
}
