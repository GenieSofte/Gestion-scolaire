using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats;

/// <summary>Fait passer la session de ListeConstituee à Transmise. Le
/// fichier lui-même (CSV) est construit côté client à partir des candidats
/// déjà chargés — GénieSchool ne transmet jamais la liste à une tierce partie
/// (bandeau "Transmission hors application" de la maquette), il ne fait que
/// suivre l'état de cette transmission humaine.</summary>
public sealed class ExporterListeCandidatsHandler : IRequestHandler<ExporterListeCandidatsCommand, Unit>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public ExporterListeCandidatsHandler(ISessionExamenRepository sessions, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(ExporterListeCandidatsCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        session.Exporter(_horloge.Maintenant);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Transmission, _horloge.Maintenant,
                ModulesAudit.Examen, nameof(GenieSoft.Domain.Entities.SessionExamen), session.Id));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
