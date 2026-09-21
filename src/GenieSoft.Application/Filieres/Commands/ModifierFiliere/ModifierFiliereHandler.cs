using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Filieres.Commands.ModifierFiliere;

public sealed class ModifierFiliereHandler : IRequestHandler<ModifierFiliereCommand, Unit>
{
    private readonly IFiliereRepository _filieres;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierFiliereHandler(IFiliereRepository filieres, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _filieres = filieres;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierFiliereCommand request, CancellationToken ct)
    {
        var filiere = await _filieres.ObtenirParIdAsync(request.FiliereId, request.EtablissementId, ct);
        if (filiere is null)
            throw new RessourceReferenceeIntrouvableException("filiere");

        filiere.Modifier(request.Nom, _horloge.Maintenant);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
