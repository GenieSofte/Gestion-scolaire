using GenieSoft.Domain.Exceptions;
using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ChangerStatutAnneeScolaire;

public sealed class ChangerStatutAnneeScolaireHandler : IRequestHandler<ChangerStatutAnneeScolaireCommand, Unit>
{
    private readonly IAnneeScolaireRepository _annees;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IPasswordHasher _hasher;

    public ChangerStatutAnneeScolaireHandler(IAnneeScolaireRepository annees, IJournalAuditRepository journalAudit, IDateTimeProvider horloge, IUnitOfWork uow,
        IUtilisateurRepository utilisateurs, IPasswordHasher hasher)
    {
        _utilisateurs = utilisateurs;
        _hasher = hasher;
        _annees = annees;
        _journalAudit = journalAudit;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutAnneeScolaireCommand request, CancellationToken ct)
    {
        var toutes = await _annees.ObtenirToutesAsync(request.EtablissementId, ct);
        var annee = toutes.FirstOrDefault(a => a.Id == request.AnneeScolaireId && !a.EstSupprime)
            ?? throw new RessourceReferenceeIntrouvableException("annee_scolaire");
        var maintenant = _horloge.Maintenant;
        // RAPPORT §218 : le statut se calcule à partir des dates ; seules restent la réouverture exceptionnelle et son inverse.
        var avant = ReglesStatutAnnee.Calculer(annee, toutes, maintenant);
        if (request.Action == ActionAnneeScolaire.Rouvrir) await VerifierMotDePasseAsync(request, maintenant, ct);

        switch (request.Action)
        {
            case ActionAnneeScolaire.Ouvrir:
                throw new DomainException("Le statut d'une année se calcule tout seul à partir de ses dates : il n'y a rien à ouvrir.");
            case ActionAnneeScolaire.Cloturer: annee.Refermer(maintenant); break;
            case ActionAnneeScolaire.Rouvrir: annee.Rouvrir(request.Motif!, avant, maintenant); break;
        }

        var apres = ReglesStatutAnnee.Calculer(annee, toutes, maintenant);
        if (apres != avant && request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
            _journalAudit.Ajouter(new Domain.Entities.JournalAudit(request.EtablissementId, utilisateurId, ActionsAudit.Modification, maintenant,
                ModulesAudit.Academique, nameof(AnneeScolaire), annee.Id,
                JsonSerializer.Serialize(new { Statut = avant.ToString() }),
                JsonSerializer.Serialize(new { Statut = apres.ToString(), request.Motif })));

        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }

    /// <summary>Travail 24 : un poste resté ouvert ne suffit pas pour rouvrir une année ; mêmes règles qu'à la connexion (échec compté, blocage).</summary>
    private async Task VerifierMotDePasseAsync(ChangerStatutAnneeScolaireCommand request, DateTime maintenant, CancellationToken ct)
    {
        var utilisateur = request.UtilisateurId is { } id ? await _utilisateurs.ObtenirParIdAsync(id, request.EtablissementId, ct) : null;
        if (utilisateur is null) throw new RessourceReferenceeIntrouvableException("Utilisateur");
        if (utilisateur.EstVerrouille(maintenant)) throw new CompteVerrouilleException(utilisateur.VerrouilleJusquA!.Value);
        if (string.IsNullOrEmpty(request.MotDePasse) || !_hasher.Verifier(request.MotDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueConnexion.SeuilTentatives, PolitiqueConnexion.DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new MotDePasseActuelIncorrectException("Mot de passe incorrect : l'année n'a pas été rouverte.");
        }
    }
}
