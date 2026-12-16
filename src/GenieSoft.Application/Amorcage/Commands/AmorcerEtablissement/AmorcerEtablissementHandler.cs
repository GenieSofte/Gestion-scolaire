using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;

public sealed class AmorcerEtablissementHandler : IRequestHandler<AmorcerEtablissementCommand, AmorcerEtablissementResult>
{
    private readonly IEtablissementRepository _etablissements;
    private readonly IPaysRepository _pays;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IRoleRepository _roles;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly ICodeRattachementRepository _codesRattachement;
    private readonly IPasswordHasher _hasher;
    private readonly IUnitOfWork _uow;

    public AmorcerEtablissementHandler(
        IEtablissementRepository etablissements,
        IPaysRepository pays,
        IUtilisateurRepository utilisateurs,
        IRoleRepository roles,
        IUtilisateurRoleRepository utilisateurRoles,
        ICodeRattachementRepository codesRattachement,
        IPasswordHasher hasher,
        IUnitOfWork uow)
    {
        _etablissements = etablissements;
        _pays = pays;
        _utilisateurs = utilisateurs;
        _roles = roles;
        _utilisateurRoles = utilisateurRoles;
        _codesRattachement = codesRattachement;
        _hasher = hasher;
        _uow = uow;
    }

    public async Task<AmorcerEtablissementResult> Handle(AmorcerEtablissementCommand request, CancellationToken ct)
    {
        var pays = await _pays.ObtenirParCodeAsync(request.CodePays, ct)
            ?? throw new DomainException($"Pays inconnu : {request.CodePays}");

        var roleAdministrateur = await _roles.ObtenirParCodeSystemeAsync("ADMINISTRATEUR", ct)
            ?? throw new DomainException("Le rôle système ADMINISTRATEUR n'est pas initialisé — vérifier les données de référence.");

        var etablissement = new Etablissement(pays.Id, request.NomEtablissement, request.Secteur);
        etablissement.AppliquerPays(pays, initialiserMentions: true, DateTime.UtcNow);
        // Code de l'école dans le lien des cartes (RAPPORT.md §231) : tiré au hasard jusqu'à en trouver un libre, avant la toute première carte.
        string codeEcole;
        do codeEcole = CodeVerificationCarte.NouveauCode(CodeVerificationCarte.LongueurCodeEcole);
        while (await _etablissements.ExisteCodeEcoleCarteAsync(codeEcole, ct));
        etablissement.AttribuerCodeEcoleCarte(codeEcole, DateTime.UtcNow);
        _etablissements.Ajouter(etablissement);

        var utilisateur = new Utilisateur(
            etablissement.Id,
            request.NomUtilisateurAdmin,
            _hasher.Hacher(request.MotDePasseAdmin),
            request.NomCompletAdmin,
            // AUDIT Z4 : le mot de passe est saisi par l'opérateur GénieSoft ; le directeur doit le remplacer à sa première connexion.
            doitChangerMotDePasse: true);
        utilisateur.DefinirAdministrateurPrincipal(true, DateTime.UtcNow); // RAPPORT.md §154 : le créateur de l'école en est le titulaire
        _utilisateurs.Ajouter(utilisateur);

        var utilisateurRole = new UtilisateurRole(etablissement.Id, utilisateur.Id, roleAdministrateur.Id, rolePrincipal: true, attribuePar: null);
        _utilisateurRoles.Ajouter(utilisateurRole);

        // Code que les postes de l'école saisissent au premier lancement (2026-10-28) : enregistré avec l'école, dans la même transaction.
        var codeRattachement = new CodeRattachementEtablissement(etablissement.Id, DateTime.UtcNow);
        _codesRattachement.Ajouter(codeRattachement);

        await _uow.EnregistrerAsync(ct);

        return new AmorcerEtablissementResult(etablissement.Id, utilisateur.Id, codeRattachement.Code);
    }
}
