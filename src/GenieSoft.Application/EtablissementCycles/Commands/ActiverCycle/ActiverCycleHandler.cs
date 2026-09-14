using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.EtablissementCycles.Commands.ActiverCycle;

public sealed class ActiverCycleHandler : IRequestHandler<ActiverCycleCommand, Guid>
{
    private readonly IEtablissementCycleActifRepository _cyclesActifs;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ActiverCycleHandler(IEtablissementCycleActifRepository cyclesActifs, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _cyclesActifs = cyclesActifs;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Guid> Handle(ActiverCycleCommand request, CancellationToken ct)
    {
        var existant = await _cyclesActifs.ObtenirParCycleAsync(request.EtablissementId, request.Cycle, ct);
        if (existant is not null)
            throw new CycleDejaActifException(request.Cycle.ToString());

        var activation = new EtablissementCycleActif(request.EtablissementId, request.Cycle, _horloge.Maintenant);

        _cyclesActifs.Ajouter(activation);
        await _uow.EnregistrerAsync(ct);

        return activation.Id;
    }
}
