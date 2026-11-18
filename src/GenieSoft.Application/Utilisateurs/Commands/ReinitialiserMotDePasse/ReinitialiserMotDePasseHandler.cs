using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

using GenieSoft.Application.Utilisateurs;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

public sealed class ReinitialiserMotDePasseHandler : IRequestHandler<ReinitialiserMotDePasseCommand, ReinitialiserMotDePasseResult>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;
    private readonly IGenerateurMotDePasse _generateurMotDePasse;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public ReinitialiserMotDePasseHandler(
        IUtilisateurRepository utilisateurs, IPasswordHasher hasher, IGenerateurMotDePasse generateurMotDePasse, IDateTimeProvider horloge,
        IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _generateurMotDePasse = generateurMotDePasse;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<ReinitialiserMotDePasseResult> Handle(ReinitialiserMotDePasseCommand request, CancellationToken ct)
    {
        // Portée établissement : une cible d'un autre établissement est indiscernable d'un identifiant inexistant.
        var cible = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurCibleId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");
        ProtectionAdministrateurPrincipal.VerifierReinitialisation(cible, request.AdministrateurId);

        var maintenant = _horloge.Maintenant;

        // Ré-authentification de l'administrateur : mêmes règles qu'à la connexion (verrouillage, échec compté).
        var administrateur = await _utilisateurs.ObtenirParIdAsync(request.AdministrateurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");
        if (administrateur.EstVerrouille(maintenant))
            throw new CompteVerrouilleException(administrateur.VerrouilleJusquA!.Value);
        if (!_hasher.Verifier(request.MotDePasseAdministrateur, administrateur.MotDePasseHash))
        {
            administrateur.EnregistrerEchecConnexion(maintenant, PolitiqueConnexion.SeuilTentatives, PolitiqueConnexion.DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new MotDePasseActuelIncorrectException("Votre mot de passe est incorrect : la réinitialisation n'a pas été faite.");
        }

        var motDePasseTemporaire = _generateurMotDePasse.Generer();
        cible.ReinitialiserMotDePasse(_hasher.Hacher(motDePasseTemporaire), maintenant);

        if (request.AdministrateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new { reinitialisation = true });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, request.AdministrateurId, ActionsAudit.ReinitialisationMotDePasse, maintenant,
                ModulesAudit.Utilisateur, nameof(Utilisateur), cible.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return new ReinitialiserMotDePasseResult(motDePasseTemporaire);
    }
}
