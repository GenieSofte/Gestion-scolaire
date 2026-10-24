using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.GenererCodesSecours;

public sealed class GenererCodesSecoursHandler : IRequestHandler<GenererCodesSecoursCommand, GenererCodesSecoursResult>
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly ICodeSecoursRepository _codes;
    private readonly IPasswordHasher _hasher;
    private readonly IGenerateurCodesSecours _generateur;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public GenererCodesSecoursHandler(
        IUtilisateurRepository utilisateurs, ICodeSecoursRepository codes, IPasswordHasher hasher, IGenerateurCodesSecours generateur,
        IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _codes = codes;
        _hasher = hasher;
        _generateur = generateur;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<GenererCodesSecoursResult> Handle(GenererCodesSecoursCommand request, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(request.UtilisateurId, request.EtablissementId, ct)
            ?? throw new RessourceReferenceeIntrouvableException("Utilisateur");
        var maintenant = _horloge.Maintenant;

        // Mêmes règles que tout mot de passe redemandé : verrouillage respecté, échec compté.
        if (utilisateur.EstVerrouille(maintenant))
            throw new CompteVerrouilleException(utilisateur.VerrouilleJusquA!.Value);
        if (!_hasher.Verifier(request.MotDePasseActuel, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueConnexion.SeuilTentatives, PolitiqueConnexion.DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new MotDePasseActuelIncorrectException("Votre mot de passe est incorrect : aucun code n'a été généré.");
        }

        foreach (var ancien in await _codes.ObtenirParUtilisateurAsync(utilisateur.Id, request.EtablissementId, ct))
            _codes.Supprimer(ancien);

        var codesBruts = _generateur.Generer(CodesSecours.NombreParSerie);
        foreach (var code in codesBruts)
            _codes.Ajouter(new CodeSecours(request.EtablissementId, utilisateur.Id, CodesSecours.Empreinte(utilisateur.Id, code), maintenant));

        _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
            request.EtablissementId, utilisateur.Id, ActionsAudit.GenerationCodesSecours, maintenant,
            ModulesAudit.Utilisateur, nameof(Utilisateur), utilisateur.Id));

        await _uow.EnregistrerAsync(ct);

        return new GenererCodesSecoursResult(codesBruts.Select(CodesSecours.Formater).ToList(), maintenant);
    }
}
