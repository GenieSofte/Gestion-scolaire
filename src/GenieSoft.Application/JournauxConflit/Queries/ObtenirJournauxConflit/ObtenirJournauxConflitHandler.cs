using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;

public sealed class ObtenirJournauxConflitHandler : IRequestHandler<ObtenirJournauxConflitQuery, IReadOnlyList<JournalConflitDto>>
{
    private readonly IJournalConflitRepository _conflits;

    public ObtenirJournauxConflitHandler(IJournalConflitRepository conflits) => _conflits = conflits;

    public async Task<IReadOnlyList<JournalConflitDto>> Handle(ObtenirJournauxConflitQuery request, CancellationToken ct)
    {
        var conflits = await _conflits.ObtenirTousAsync(request.EtablissementId, ct);

        return conflits
            .Where(c => !request.Statut.HasValue || c.Statut == request.Statut)
            .Select(c => new JournalConflitDto(
                c.Id, c.NomTable, c.EnregistrementId, c.AppareilSource1Id, c.AppareilSource2Id,
                c.DonneesConflit, c.Statut, c.DetecteLe, c.ResoluLe, c.ResoluParId))
            .ToList();
    }
}
