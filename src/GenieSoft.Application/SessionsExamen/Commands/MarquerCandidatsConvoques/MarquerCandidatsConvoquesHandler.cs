using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;

public sealed class MarquerCandidatsConvoquesHandler : IRequestHandler<MarquerCandidatsConvoquesCommand, Unit>
{
    private readonly ISessionExamenRepository _sessions;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public MarquerCandidatsConvoquesHandler(ISessionExamenRepository sessions, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _sessions = sessions;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(MarquerCandidatsConvoquesCommand request, CancellationToken ct)
    {
        var session = await _sessions.ObtenirParIdAsync(request.SessionExamenId, request.EtablissementId, ct);
        if (session is null)
            throw new RessourceReferenceeIntrouvableException("session d'examen");

        session.MarquerConvoques(_horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
