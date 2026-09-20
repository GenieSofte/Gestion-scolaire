using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ArchiverMatiere;

public sealed class ArchiverMatiereHandler : IRequestHandler<ArchiverMatiereCommand, Unit>
{
    private readonly IMatiereRepository _matieres;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ArchiverMatiereHandler(IMatiereRepository matieres, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _matieres = matieres;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverMatiereCommand request, CancellationToken ct)
    {
        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matiere");

        matiere.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
