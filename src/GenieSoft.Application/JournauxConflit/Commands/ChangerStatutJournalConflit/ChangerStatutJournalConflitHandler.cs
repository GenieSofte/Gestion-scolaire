using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;

public sealed class ChangerStatutJournalConflitHandler : IRequestHandler<ChangerStatutJournalConflitCommand, Unit>
{
    private readonly IJournalConflitRepository _conflits;
    private readonly IUnitOfWork _uow;

    public ChangerStatutJournalConflitHandler(IJournalConflitRepository conflits, IUnitOfWork uow)
    {
        _conflits = conflits;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutJournalConflitCommand request, CancellationToken ct)
    {
        var conflit = await _conflits.ObtenirParIdAsync(request.ConflitId, request.EtablissementId, ct);
        if (conflit is null)
            throw new RessourceReferenceeIntrouvableException("journal de conflit");

        conflit.ChangerStatut(request.NouveauStatut, request.ResoluPar, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
