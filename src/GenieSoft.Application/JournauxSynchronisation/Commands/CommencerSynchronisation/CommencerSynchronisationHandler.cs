using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;

public sealed class CommencerSynchronisationHandler : IRequestHandler<CommencerSynchronisationCommand, Guid>
{
    private readonly IAppareilRepository _appareils;
    private readonly IJournalSynchronisationRepository _journaux;
    private readonly IUnitOfWork _uow;

    public CommencerSynchronisationHandler(IAppareilRepository appareils, IJournalSynchronisationRepository journaux, IUnitOfWork uow)
    {
        _appareils = appareils;
        _journaux = journaux;
        _uow = uow;
    }

    public async Task<Guid> Handle(CommencerSynchronisationCommand request, CancellationToken ct)
    {
        var appareil = await _appareils.ObtenirParIdAsync(request.AppareilId, request.EtablissementId, ct);
        if (appareil is null)
            throw new RessourceReferenceeIntrouvableException("appareil");

        var journal = new JournalSynchronisation(request.EtablissementId, request.AppareilId, DateTime.UtcNow);

        _journaux.Ajouter(journal);
        await _uow.EnregistrerAsync(ct);

        return journal.Id;
    }
}
