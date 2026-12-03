using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.EtablissementTypesEnseignement.Commands.ActiverTypeEnseignement;

public sealed class ActiverTypeEnseignementHandler : IRequestHandler<ActiverTypeEnseignementCommand, Guid>
{
    private readonly IEtablissementTypeEnseignementActifRepository _typesActifs;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ActiverTypeEnseignementHandler(IEtablissementTypeEnseignementActifRepository typesActifs, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _typesActifs = typesActifs;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Guid> Handle(ActiverTypeEnseignementCommand request, CancellationToken ct)
    {
        var existants = await _typesActifs.ObtenirTousAsync(request.EtablissementId, ct);
        if (EtablissementTypeEnseignementActif.MotifRefus(existants, request.TypeEnseignement) is { } motif)
            throw new TypeEnseignementDejaActifException(motif);

        var activation = new EtablissementTypeEnseignementActif(request.EtablissementId, request.TypeEnseignement, _horloge.Maintenant);

        _typesActifs.Ajouter(activation);
        await _uow.EnregistrerAsync(ct);

        return activation.Id;
    }
}
