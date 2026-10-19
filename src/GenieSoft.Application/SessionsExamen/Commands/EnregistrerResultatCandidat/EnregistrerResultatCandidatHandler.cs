using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.EnregistrerResultatCandidat;

/// <summary>Refuse tant que la session n'est pas au moins "Convoques" (les
/// boutons Admis(e)/Ajourné(e) de la maquette sont désactivés jusque-là).
/// Fait automatiquement passer la session à ResultatsRecus dès que TOUS ses
/// candidats ont un résultat autre que EnAttente — pas d'action manuelle
/// dédiée pour cette dernière transition, elle découle de l'état réel des
/// candidats.</summary>
public sealed class EnregistrerResultatCandidatHandler : IRequestHandler<EnregistrerResultatCandidatCommand, Unit>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly ICandidatExamenRepository _candidats;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public EnregistrerResultatCandidatHandler(
        ISessionExamenRepository sessions, ICandidatExamenRepository candidats, IDateTimeProvider horloge,
        IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _candidats = candidats;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(EnregistrerResultatCandidatCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        if (session.Etape is not (EtapeSessionExamen.Convoques or EtapeSessionExamen.ResultatsRecus))
            throw new ErreurValidationException(["Les candidats doivent d'abord être marqués convoqués."]);

        var candidat = await _candidats.ObtenirParIdAsync(request.CandidatExamenId, request.EtablissementId, ct);
        if (candidat is null || candidat.SessionExamenId != session.Id)
            throw new RessourceReferenceeIntrouvableException("candidat");

        var ancienResultat = candidat.Resultat;
        candidat.DefinirResultat(request.Resultat, _horloge.Maintenant);

        if (session.Etape == EtapeSessionExamen.Convoques)
        {
            var tousLesCandidats = await _candidats.ObtenirParSessionAsync(session.Id, request.EtablissementId, ct);
            if (tousLesCandidats.All(c => c.Resultat != ResultatExamen.EnAttente))
                session.MarquerResultatsRecus(_horloge.Maintenant);
        }

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.EnregistrementResultat, _horloge.Maintenant,
                ModulesAudit.Examen, nameof(GenieSoft.Domain.Entities.CandidatExamen), candidat.Id,
                JsonSerializer.Serialize(new { Resultat = ancienResultat.ToString() }),
                JsonSerializer.Serialize(new { Resultat = candidat.Resultat.ToString() })));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
