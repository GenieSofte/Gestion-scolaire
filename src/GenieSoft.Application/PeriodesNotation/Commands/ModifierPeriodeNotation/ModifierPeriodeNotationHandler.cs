using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.PeriodesNotation.Commands.ModifierPeriodeNotation;

public sealed class ModifierPeriodeNotationHandler : IRequestHandler<ModifierPeriodeNotationCommand, Unit>
{
    private readonly IPeriodeNotationRepository _periodesNotation;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierPeriodeNotationHandler(IPeriodeNotationRepository periodesNotation, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _periodesNotation = periodesNotation;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierPeriodeNotationCommand request, CancellationToken ct)
    {
        var periode = await _periodesNotation.ObtenirParIdAsync(request.PeriodeNotationId, request.EtablissementId, ct);
        if (periode is null)
            throw new RessourceReferenceeIntrouvableException("periode_notation");

        periode.Modifier(request.Nom, request.DateDebut, request.DateFin, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
