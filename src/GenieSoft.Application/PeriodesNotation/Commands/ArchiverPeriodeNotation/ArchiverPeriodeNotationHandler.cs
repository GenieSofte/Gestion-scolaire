using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Commands.ArchiverPeriodeNotation;

public sealed class ArchiverPeriodeNotationHandler : IRequestHandler<ArchiverPeriodeNotationCommand, Unit>
{
    private readonly IPeriodeNotationRepository _periodesNotation;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverPeriodeNotationHandler(IPeriodeNotationRepository periodesNotation, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _periodesNotation = periodesNotation;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverPeriodeNotationCommand request, CancellationToken ct)
    {
        var periode = await _periodesNotation.ObtenirParIdAsync(request.PeriodeNotationId, request.EtablissementId, ct);
        if (periode is null)
            throw new RessourceReferenceeIntrouvableException("periode_notation");

        periode.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
