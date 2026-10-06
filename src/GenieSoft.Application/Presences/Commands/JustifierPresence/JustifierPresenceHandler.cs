using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.JustifierPresence;

public sealed class JustifierPresenceHandler : IRequestHandler<JustifierPresenceCommand, Unit>
{
    private readonly IPresenceRepository _presences;
    private readonly IHistoriquePresenceRepository _historique;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public JustifierPresenceHandler(
        IPresenceRepository presences, IHistoriquePresenceRepository historique, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _presences = presences;
        _historique = historique;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(JustifierPresenceCommand request, CancellationToken ct)
    {
        var presence = await _presences.ObtenirParIdAsync(request.PresenceId, request.EtablissementId, ct);
        if (presence is null)
            throw new RessourceReferenceeIntrouvableException("présence");

        var ancienneJustification = presence.JustificationStatut;
        var maintenant = _horloge.Maintenant;

        presence.Justifier(request.NouveauStatut, maintenant);

        _historique.Ajouter(new HistoriquePresence(
            request.EtablissementId, presence.Id, TypeActionHistoriquePresence.Justification,
            ancienStatut: null, nouveauStatut: null, ancienMotifAbsenceId: null, nouveauMotifAbsenceId: null,
            ancienneJustification, request.NouveauStatut, request.UtilisateurId, maintenant));

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
