using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;

public sealed class CreerUtilisateurHandler : IRequestHandler<CreerUtilisateurCommand, CreerUtilisateurResult>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IRoleRepository _roles;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPasswordHasher _hasher;
    private readonly IGenerateurMotDePasse _generateurMotDePasse;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;
    private readonly IEnseignantRepository _enseignants;

    public CreerUtilisateurHandler(
        IUtilisateurRepository utilisateurs, IRoleRepository roles, IUtilisateurRoleRepository utilisateurRoles,
        IPasswordHasher hasher, IGenerateurMotDePasse generateurMotDePasse,
        IJournalAuditRepository journalAudit, IUnitOfWork uow, IEnseignantRepository enseignants)
    {
        _enseignants = enseignants;
        _utilisateurs = utilisateurs;
        _roles = roles;
        _utilisateurRoles = utilisateurRoles;
        _hasher = hasher;
        _generateurMotDePasse = generateurMotDePasse;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<CreerUtilisateurResult> Handle(CreerUtilisateurCommand request, CancellationToken ct)
    {
        var existant = await _utilisateurs.ObtenirParNomUtilisateurAsync(request.NomUtilisateur, request.EtablissementId, ct);
        if (existant is not null)
            throw new NomUtilisateurDejaPrisException(request.NomUtilisateur);

        var role = await _roles.ObtenirParIdAsync(request.RoleId, ct);
        if (role is null || (!role.Systeme && role.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("rôle");

        // Un compte Enseignant est toujours lié à une fiche existante (RAPPORT.md §143) : sans elle, il ne saurait pas quelles classes voir.
        Enseignant? enseignant = null;
        if (role.Code == PerimetreEnseignant.CodeRole)
        {
            if (request.EnseignantId is not { } enseignantId || enseignantId == Guid.Empty)
                throw new DomainException("Choisissez l'enseignant à qui appartient ce compte : un compte Enseignant est toujours lié à sa fiche.");
            enseignant = await _enseignants.ObtenirParIdAsync(enseignantId, request.EtablissementId, ct)
                ?? throw new RessourceReferenceeIntrouvableException("enseignant");
        }
        else if (request.EnseignantId is not null)
        {
            throw new DomainException("Seul un compte du rôle Enseignant peut être lié à une fiche enseignant.");
        }

        var motDePasseTemporaire = _generateurMotDePasse.Generer();
        var utilisateur = new Utilisateur(
            request.EtablissementId,
            request.NomUtilisateur,
            _hasher.Hacher(motDePasseTemporaire),
            request.NomComplet,
            request.Telephone,
            request.Email,
            doitChangerMotDePasse: true);

        enseignant?.LierCompte(utilisateur.Id, DateTime.UtcNow);
        _utilisateurs.Ajouter(utilisateur);
        _utilisateurRoles.Ajouter(new UtilisateurRole(request.EtablissementId, utilisateur.Id, request.RoleId, rolePrincipal: true, request.CreePar));

        if (request.CreePar is { } creePar && creePar != Guid.Empty)
        {
            var maintenant = DateTime.UtcNow;
            var nouvellesValeurs = JsonSerializer.Serialize(new { request.NomUtilisateur, request.NomComplet });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, creePar, ActionsAudit.Creation, maintenant,
                ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateur.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return new CreerUtilisateurResult(utilisateur.Id, motDePasseTemporaire);
    }
}
