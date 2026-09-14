using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;

public sealed class TerminerSynchronisationHandler : IRequestHandler<TerminerSynchronisationCommand, Unit>
{
    private readonly IJournalSynchronisationRepository _journaux;
    private readonly IAppareilRepository _appareils;
    private readonly IUnitOfWork _uow;

    public TerminerSynchronisationHandler(IJournalSynchronisationRepository journaux, IAppareilRepository appareils, IUnitOfWork uow)
    {
        _journaux = journaux;
        _appareils = appareils;
        _uow = uow;
    }

    public async Task<Unit> Handle(TerminerSynchronisationCommand request, CancellationToken ct)
    {
        var journal = await _journaux.ObtenirParIdAsync(request.JournalSynchronisationId, request.EtablissementId, ct);
        if (journal is null)
            throw new RessourceReferenceeIntrouvableException("journal de synchronisation");

        var maintenant = DateTime.UtcNow;
        journal.Terminer(request.EnregistrementsPousses, request.EnregistrementsTires, maintenant, maintenant);

        var appareil = await _appareils.ObtenirParIdAsync(journal.AppareilId, request.EtablissementId, ct);
        appareil?.MarquerSynchronise(maintenant, maintenant);

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
