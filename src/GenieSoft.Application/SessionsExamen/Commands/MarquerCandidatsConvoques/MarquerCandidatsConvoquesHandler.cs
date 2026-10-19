using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;

public sealed class MarquerCandidatsConvoquesHandler : IRequestHandler<MarquerCandidatsConvoquesCommand, Unit>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public MarquerCandidatsConvoquesHandler(ISessionExamenRepository sessions, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(MarquerCandidatsConvoquesCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        session.MarquerConvoques(_horloge.Maintenant);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Convocation, _horloge.Maintenant,
                ModulesAudit.Examen, nameof(GenieSoft.Domain.Entities.SessionExamen), session.Id));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
