using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirAppareils;

public sealed class ObtenirAppareilsHandler : IRequestHandler<ObtenirAppareilsQuery, IReadOnlyList<AppareilDto>>
{
    private readonly IAppareilRepository _appareils;

    public ObtenirAppareilsHandler(IAppareilRepository appareils) => _appareils = appareils;

    public async Task<IReadOnlyList<AppareilDto>> Handle(ObtenirAppareilsQuery request, CancellationToken ct)
    {
        var appareils = await _appareils.ObtenirTousAsync(request.EtablissementId, ct);
        return appareils.Select(a => new AppareilDto(a.Id, a.NomAppareil, a.TypeAppareil, a.DerniereSync)).ToList();
    }
}
