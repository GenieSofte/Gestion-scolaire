using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AutorisationsSortie.Commands.ChangerStatutAutorisationSortie;

public sealed class ChangerStatutAutorisationSortieHandler : IRequestHandler<ChangerStatutAutorisationSortieCommand, Unit>
{
    private readonly IAutorisationSortieRepository _autorisations;
    private readonly IUnitOfWork _uow;

    public ChangerStatutAutorisationSortieHandler(IAutorisationSortieRepository autorisations, IUnitOfWork uow)
    {
        _autorisations = autorisations;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutAutorisationSortieCommand request, CancellationToken ct)
    {
        var autorisation = await _autorisations.ObtenirParIdAsync(request.AutorisationId, request.EtablissementId, ct);
        if (autorisation is null)
            throw new RessourceReferenceeIntrouvableException("autorisation de sortie");

        autorisation.ChangerStatut(request.NouveauStatut, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
