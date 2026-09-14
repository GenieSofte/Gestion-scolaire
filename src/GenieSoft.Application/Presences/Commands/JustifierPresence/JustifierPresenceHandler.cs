using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Commands.JustifierPresence;

public sealed class JustifierPresenceHandler : IRequestHandler<JustifierPresenceCommand, Unit>
{
    private readonly IPresenceRepository _presences;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public JustifierPresenceHandler(IPresenceRepository presences, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _presences = presences;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(JustifierPresenceCommand request, CancellationToken ct)
    {
        var presence = await _presences.ObtenirParIdAsync(request.PresenceId, request.EtablissementId, ct);
        if (presence is null)
            throw new RessourceReferenceeIntrouvableException("présence");

        presence.Justifier(request.NouveauStatut, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
