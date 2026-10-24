using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.RecupererCompteParCodeSecours;

public sealed class RecupererCompteParCodeSecoursHandler : IRequestHandler<RecupererCompteParCodeSecoursCommand, RecupererCompteParCodeSecoursResult>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly ICodeSecoursRepository _codes;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public RecupererCompteParCodeSecoursHandler(
        IUtilisateurRepository utilisateurs, ICodeSecoursRepository codes, IPasswordHasher hasher,
        IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _codes = codes;
        _hasher = hasher;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<RecupererCompteParCodeSecoursResult> Handle(RecupererCompteParCodeSecoursCommand request, CancellationToken ct)
    {
        // Le nouveau mot de passe est contrôlé EN PREMIER : ce contrôle ne dépend pas du compte (rien à apprendre), et un code valable
        // n'est jamais consommé pour un mot de passe qui serait refusé.
        var regles = ReglesMotDePasse.Valider(request.NouveauMotDePasse, identifiant: request.NomUtilisateur);
        if (!regles.EstValide)
            throw new ErreurValidationException(regles.Erreurs.Select(e => e.Message));

        var utilisateur = await _utilisateurs.ObtenirParNomUtilisateurAsync(request.NomUtilisateur, request.EtablissementId, ct)
            ?? throw new CodeSecoursInvalideException();
        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
            throw new CodeSecoursInvalideException();

        var codes = await _codes.ObtenirParUtilisateurAsync(utilisateur.Id, request.EtablissementId, ct);
        var code = codes.FirstOrDefault(c => c.Correspond(request.CodeSecours));
        if (code is null)
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueConnexion.SeuilTentatives, PolitiqueConnexion.DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new CodeSecoursInvalideException();
        }

        // Le code est le bon : son détenteur est le titulaire du compte, il peut apprendre que le compte est désactivé.
        if (!utilisateur.Actif)
            throw new CompteDesactiveException();

        code.Utiliser(maintenant);
        utilisateur.ChangerMotDePasse(_hasher.Hacher(request.NouveauMotDePasse), maintenant);

        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, utilisateur.Id, ActionsAudit.RecuperationCodeSecours, maintenant,
            ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateur.Id));

        await _uow.EnregistrerAsync(ct);

        return new RecupererCompteParCodeSecoursResult(codes.Count(c => !c.EstUtilise));
    }
}
