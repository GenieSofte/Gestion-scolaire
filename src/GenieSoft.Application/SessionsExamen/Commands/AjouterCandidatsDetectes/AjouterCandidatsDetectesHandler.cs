using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AjouterCandidatsDetectes;

/// <summary>Point 12.3 de l'audit (détection automatique des inscriptions) — applique les
/// candidats détectés par <see cref="GenieSoft.Application.SessionsExamen.Queries.DetecterNouveauxCandidats.DetecterNouveauxCandidatsHandler"/>.
/// Re-détecte ici plutôt que d'accepter une liste fournie par l'appelant : entre l'affichage
/// de la détection et le clic sur "Ajouter", une autre modification a pu avoir lieu (nouvelle
/// inscription, transmission de la liste) — ne jamais faire confiance à un instantané
/// potentiellement périmé. Même permission que la création ("session_examen.creer"), même
/// famille d'opération que l'ajout de classe (12.2) : constituer la liste de candidats.</summary>
public sealed class AjouterCandidatsDetectesHandler : IRequestHandler<AjouterCandidatsDetectesCommand, int>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly ICandidatExamenRepository _candidats;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEleveRepository _eleves;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public AjouterCandidatsDetectesHandler(
        ISessionExamenRepository sessions, ICandidatExamenRepository candidats, IInscriptionRepository inscriptions,
        IEleveRepository eleves, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _sessions = sessions;
        _candidats = candidats;
        _inscriptions = inscriptions;
        _eleves = eleves;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<int> Handle(AjouterCandidatsDetectesCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        if (session.Etape != EtapeSessionExamen.ListeConstituee)
            throw new ErreurValidationException(["De nouveaux candidats ne peuvent être ajoutés qu'avant la transmission de la liste."]);

        var candidatsExistants = await _candidats.ObtenirParSessionAsync(session.Id, request.EtablissementId, ct);
        var inscriptions = await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        var eleves = await _eleves.ObtenirTousAsync(request.EtablissementId, ct);

        var detectes = DetectionNouveauxCandidats.Detecter(candidatsExistants, inscriptions, eleves);

        if (detectes.Count == 0)
            throw new ErreurValidationException(["Aucun nouveau candidat détecté."]);

        foreach (var (eleveId, classeId) in detectes)
        {
            _candidats.Ajouter(new CandidatExamen(request.EtablissementId, session.Id, eleveId, classeId));
        }

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                Source = "DetectionAutomatique",
                NombreCandidatsAjoutes = detectes.Count,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.AjoutCandidats, _horloge.Maintenant,
                ModulesAudit.Examen, nameof(SessionExamen), session.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return detectes.Count;
    }
}
