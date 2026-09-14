using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;

public sealed class EchouerSynchronisationHandler : IRequestHandler<EchouerSynchronisationCommand, Unit>
{
    private readonly IJournalSynchronisationRepository _journaux;
    private readonly IUnitOfWork _uow;

    public EchouerSynchronisationHandler(IJournalSynchronisationRepository journaux, IUnitOfWork uow)
    {
        _journaux = journaux;
        _uow = uow;
    }

    public async Task<Unit> Handle(EchouerSynchronisationCommand request, CancellationToken ct)
    {
        var journal = await _journaux.ObtenirParIdAsync(request.JournalSynchronisationId, request.EtablissementId, ct);
        if (journal is null)
            throw new RessourceReferenceeIntrouvableException("journal de synchronisation");

        var maintenant = DateTime.UtcNow;
        journal.Echouer(maintenant, maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
