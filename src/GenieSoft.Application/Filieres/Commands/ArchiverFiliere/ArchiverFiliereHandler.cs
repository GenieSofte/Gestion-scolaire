using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Filieres.Commands.ArchiverFiliere;

public sealed class ArchiverFiliereHandler : IRequestHandler<ArchiverFiliereCommand, Unit>
{
    private readonly IFiliereRepository _filieres;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverFiliereHandler(IFiliereRepository filieres, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _filieres = filieres;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverFiliereCommand request, CancellationToken ct)
    {
        var filiere = await _filieres.ObtenirParIdAsync(request.FiliereId, request.EtablissementId, ct);
        if (filiere is null)
            throw new RessourceReferenceeIntrouvableException("filiere");

        filiere.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
