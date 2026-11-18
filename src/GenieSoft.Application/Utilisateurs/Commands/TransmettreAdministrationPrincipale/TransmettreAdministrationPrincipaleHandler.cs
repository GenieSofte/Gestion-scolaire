using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.TransmettreAdministrationPrincipale;

public sealed class TransmettreAdministrationPrincipaleHandler(
    IUtilisateurRepository utilisateurs, IUtilisateurRoleRepository utilisateurRoles, IRoleRepository roles, IPasswordHasher hasher,
    IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    : IRequestHandler<TransmettreAdministrationPrincipaleCommand, Unit>
{
    public const string CodeRoleAdministrateur = "ADMINISTRATEUR";

    public async Task<Unit> Handle(TransmettreAdministrationPrincipaleCommand request, CancellationToken ct)
    {
        var maintenant = horloge.Maintenant;
        var acteur = await utilisateurs.ObtenirParIdAsync(request.ActeurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");
        if (!acteur.EstAdministrateurPrincipal)
            throw new AdministrateurPrincipalProtegeException("Seul l'administrateur principal peut transmettre ce rôle.");

        // Mêmes règles qu'à la connexion : verrouillage et échec compté.
        if (acteur.EstVerrouille(maintenant))
            throw new CompteVerrouilleException(acteur.VerrouilleJusquA!.Value);
        if (!hasher.Verifier(request.MotDePasse, acteur.MotDePasseHash))
        {
            acteur.EnregistrerEchecConnexion(maintenant, PolitiqueConnexion.SeuilTentatives, PolitiqueConnexion.DureeVerrouillage);
            await uow.EnregistrerAsync(ct);
            throw new MotDePasseActuelIncorrectException("Votre mot de passe est incorrect : le rôle n'a pas été transmis.");
        }

        // Portée établissement : un successeur d'une autre école est indiscernable d'un identifiant inexistant.
        var successeur = await utilisateurs.ObtenirParIdAsync(request.SuccesseurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");
        if (!successeur.Actif || !await EstAdministrateurAsync(successeur.Id, ct))
            throw new AdministrateurPrincipalProtegeException("Le rôle ne peut être transmis qu'à un administrateur actif de l'établissement.");

        acteur.DefinirAdministrateurPrincipal(false, maintenant);
        successeur.DefinirAdministrateurPrincipal(true, maintenant);
        journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, acteur.Id, ActionsAudit.TransmissionAdministrationPrincipale, maintenant, ModulesAudit.Utilisateur,
            nameof(Utilisateur), successeur.Id, JsonSerializer.Serialize(new { administrateurPrincipal = acteur.Id }),
            JsonSerializer.Serialize(new { administrateurPrincipal = successeur.Id })));

        await uow.EnregistrerAsync(ct); // une seule transaction : jamais zéro ni deux titulaires
        return Unit.Value;
    }

    private async Task<bool> EstAdministrateurAsync(Guid utilisateurId, CancellationToken ct)
    {
        foreach (var attribution in await utilisateurRoles.ObtenirParUtilisateurAsync(utilisateurId, ct))
            if (await roles.ObtenirParIdAsync(attribution.RoleId, ct) is { Systeme: true, Code: CodeRoleAdministrateur })
                return true;
        return false;
    }
}
