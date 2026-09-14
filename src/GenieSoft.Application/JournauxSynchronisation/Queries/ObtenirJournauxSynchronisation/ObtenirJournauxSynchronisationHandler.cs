using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;

public sealed class ObtenirJournauxSynchronisationHandler : IRequestHandler<ObtenirJournauxSynchronisationQuery, IReadOnlyList<JournalSynchronisationDto>>
{
    private readonly IJournalSynchronisationRepository _journaux;

    public ObtenirJournauxSynchronisationHandler(IJournalSynchronisationRepository journaux) => _journaux = journaux;

    public async Task<IReadOnlyList<JournalSynchronisationDto>> Handle(ObtenirJournauxSynchronisationQuery request, CancellationToken ct)
    {
        var journaux = await _journaux.ObtenirTousAsync(request.EtablissementId, ct);

        return journaux
            .Where(j => !request.AppareilId.HasValue || j.AppareilId == request.AppareilId)
            .Select(j => new JournalSynchronisationDto(
                j.Id, j.AppareilId, j.DebutSync, j.FinSync, j.EnregistrementsPousses, j.EnregistrementsTires, j.Statut))
            .ToList();
    }
}
