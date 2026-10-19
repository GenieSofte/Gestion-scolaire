using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AnnulerConvocationSessionExamen;

/// <summary>Point 12.1 de l'audit (retour en arrière) — annule la convocation des candidats,
/// symétrique d'<see cref="GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques.MarquerCandidatsConvoquesHandler"/>.
/// Même permission que la convocation ("session_examen.convoquer"). Ne touche jamais aux
/// candidats : si certains ont déjà un résultat saisi, ce retour en arrière les laisse tels
/// quels (voir <see cref="GenieSoft.Domain.Entities.SessionExamen.AnnulerConvocation"/>).</summary>
public sealed class AnnulerConvocationSessionExamenHandler : IRequestHandler<AnnulerConvocationSessionExamenCommand, Unit>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public AnnulerConvocationSessionExamenHandler(
        ISessionExamenRepository sessions, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(AnnulerConvocationSessionExamenCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        var ancienneEtape = session.Etape;
        session.AnnulerConvocation(_horloge.Maintenant);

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
