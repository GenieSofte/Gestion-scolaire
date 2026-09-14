using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.HistoriqueScolaire.Queries.ObtenirHistoriqueScolaire;

public sealed class ObtenirHistoriqueScolaireHandler : IRequestHandler<ObtenirHistoriqueScolaireQuery, IReadOnlyList<HistoriqueScolaireDto>>
{
    private readonly IHistoriqueScolaireRepository _historiques;

    public ObtenirHistoriqueScolaireHandler(IHistoriqueScolaireRepository historiques) => _historiques = historiques;

    public async Task<IReadOnlyList<HistoriqueScolaireDto>> Handle(ObtenirHistoriqueScolaireQuery request, CancellationToken ct)
    {
        var historiques = await _historiques.ObtenirTousAsync(request.EtablissementId, ct);
        return historiques.Select(h => new HistoriqueScolaireDto(
            h.Id, h.EleveId, h.AnneeScolaire, h.NomEtablissement, h.NiveauClasse, h.MoyenneGenerale, h.Rang, h.Decision)).ToList();
    }
}
