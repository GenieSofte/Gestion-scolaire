using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AnnulerTransmissionSessionExamen;

/// <summary>Point 12.1 de l'audit (retour en arrière) — annule la transmission d'une liste de
/// candidats, symétrique d'<see cref="GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats.ExporterListeCandidatsHandler"/>.
/// Même permission que la transmission ("session_examen.transmettre") : annuler une action
/// est réservé à qui peut faire cette action. Ne touche jamais aux candidats (voir
/// <see cref="GenieSoft.Domain.Entities.SessionExamen.AnnulerTransmission"/>).</summary>
public sealed class AnnulerTransmissionSessionExamenHandler : IRequestHandler<AnnulerTransmissionSessionExamenCommand, Unit>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public AnnulerTransmissionSessionExamenHandler(
        ISessionExamenRepository sessions, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(AnnulerTransmissionSessionExamenCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        var ancienneEtape = session.Etape;
        session.AnnulerTransmission(_horloge.Maintenant);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Annulation, _horloge.Maintenant,
                ModulesAudit.Examen, nameof(GenieSoft.Domain.Entities.SessionExamen), session.Id,
                JsonSerializer.Serialize(new { Etape = ancienneEtape.ToString() }),
                JsonSerializer.Serialize(new { Etape = session.Etape.ToString() })));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
