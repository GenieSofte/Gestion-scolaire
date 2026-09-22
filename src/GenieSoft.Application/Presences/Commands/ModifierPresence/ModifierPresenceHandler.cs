using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.ModifierPresence;

public sealed class ModifierPresenceHandler : IRequestHandler<ModifierPresenceCommand, Unit>
{
    private readonly IPresenceRepository _presences;
    private readonly IMotifAbsenceRepository _motifs;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierPresenceHandler(
        IPresenceRepository presences, IMotifAbsenceRepository motifs, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _presences = presences;
        _motifs = motifs;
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

        presence.Modifier(request.Statut, request.MotifAbsenceId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
