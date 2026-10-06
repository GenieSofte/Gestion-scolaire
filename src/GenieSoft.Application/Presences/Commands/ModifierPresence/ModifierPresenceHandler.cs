using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.ModifierPresence;

public sealed class ModifierPresenceHandler : IRequestHandler<ModifierPresenceCommand, Unit>
{
    private readonly IPresenceRepository _presences;
    private readonly IMotifAbsenceRepository _motifs;
    private readonly IHistoriquePresenceRepository _historique;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierPresenceHandler(
        IPresenceRepository presences, IMotifAbsenceRepository motifs, IHistoriquePresenceRepository historique,
        IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _presences = presences;
        _motifs = motifs;
        _historique = historique;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierPresenceCommand request, CancellationToken ct)
    {
        var presence = await _presences.ObtenirParIdAsync(request.PresenceId, request.EtablissementId, ct);
        if (presence is null)
            throw new RessourceReferenceeIntrouvableException("présence");

        if (request.MotifAbsenceId.HasValue)
        {
            var motif = await _motifs.ObtenirParIdAsync(request.MotifAbsenceId.Value, ct);
            if (motif is null || (!motif.Systeme && motif.EtablissementId != request.EtablissementId))
                throw new RessourceReferenceeIntrouvableException("motif d'absence");
        }

        var ancienStatut = presence.Statut;
        var ancienMotifAbsenceId = presence.MotifAbsenceId;
        var maintenant = _horloge.Maintenant;

        presence.Modifier(request.Statut, request.MotifAbsenceId, maintenant);

        _historique.Ajouter(new HistoriquePresence(
            request.EtablissementId, presence.Id, TypeActionHistoriquePresence.Modification,
            ancienStatut, request.Statut, ancienMotifAbsenceId, request.MotifAbsenceId,
            ancienneJustification: null, nouvelleJustification: null, request.UtilisateurId, maintenant));

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
