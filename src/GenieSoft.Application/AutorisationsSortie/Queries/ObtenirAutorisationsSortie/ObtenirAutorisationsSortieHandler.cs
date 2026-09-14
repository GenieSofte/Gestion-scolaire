using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AutorisationsSortie.Queries.ObtenirAutorisationsSortie;

public sealed class ObtenirAutorisationsSortieHandler : IRequestHandler<ObtenirAutorisationsSortieQuery, IReadOnlyList<AutorisationSortieDto>>
{
    private readonly IAutorisationSortieRepository _autorisations;

    public ObtenirAutorisationsSortieHandler(IAutorisationSortieRepository autorisations) => _autorisations = autorisations;

    public async Task<IReadOnlyList<AutorisationSortieDto>> Handle(ObtenirAutorisationsSortieQuery request, CancellationToken ct)
    {
        var autorisations = await _autorisations.ObtenirTousAsync(request.EtablissementId, ct);
        return autorisations.Select(a => new AutorisationSortieDto(
            a.Id, a.EleveId, a.Date, a.HeureDebut, a.HeureFin, a.Motif, a.NomPersonneAutorisee,
            a.TelephonePersonneAutorisee, a.ConsentementParentPapier, a.Statut, a.EnregistrePar)).ToList();
    }
}
