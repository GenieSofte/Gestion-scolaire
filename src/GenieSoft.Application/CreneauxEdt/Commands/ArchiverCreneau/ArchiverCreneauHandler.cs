using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.ArchiverCreneau;

public sealed class ArchiverCreneauHandler : IRequestHandler<ArchiverCreneauCommand, Unit>
{
    private readonly ICreneauEdtRepository _creneaux;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverCreneauHandler(ICreneauEdtRepository creneaux, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _creneaux = creneaux;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverCreneauCommand request, CancellationToken ct)
    {
        var creneau = await _creneaux.ObtenirParIdAsync(request.CreneauId, request.EtablissementId, ct);
        if (creneau is null)
            throw new RessourceReferenceeIntrouvableException("créneau");

        creneau.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
