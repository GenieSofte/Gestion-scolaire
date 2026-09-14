using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.IncidentsDisciplinaires.Commands.ChangerStatutIncidentDisciplinaire;

public sealed class ChangerStatutIncidentDisciplinaireHandler : IRequestHandler<ChangerStatutIncidentDisciplinaireCommand, Unit>
{
    private readonly IIncidentDisciplinaireRepository _incidents;
    private readonly IUnitOfWork _uow;

    public ChangerStatutIncidentDisciplinaireHandler(IIncidentDisciplinaireRepository incidents, IUnitOfWork uow)
    {
        _incidents = incidents;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutIncidentDisciplinaireCommand request, CancellationToken ct)
    {
        var incident = await _incidents.ObtenirParIdAsync(request.IncidentId, request.EtablissementId, ct);
        if (incident is null)
            throw new RessourceReferenceeIntrouvableException("incident disciplinaire");

        incident.ChangerStatut(request.NouveauStatut, DateTime.UtcNow);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
