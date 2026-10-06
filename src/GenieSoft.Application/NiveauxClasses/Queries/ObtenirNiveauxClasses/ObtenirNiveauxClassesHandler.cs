using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Queries.ObtenirNiveauxClasses;

public sealed class ObtenirNiveauxClassesHandler : IRequestHandler<ObtenirNiveauxClassesQuery, IReadOnlyList<NiveauClasseDto>>
{
    private readonly INiveauClasseRepository _niveauxClasses;

    public ObtenirNiveauxClassesHandler(INiveauClasseRepository niveauxClasses) => _niveauxClasses = niveauxClasses;

    public async Task<IReadOnlyList<NiveauClasseDto>> Handle(ObtenirNiveauxClassesQuery request, CancellationToken ct)
    {
        var niveaux = await _niveauxClasses.ObtenirTousAsync(request.EtablissementId, ct);
        return niveaux
            .Select(n => new NiveauClasseDto(n.Id, n.Nom, n.Cycle, n.TypeExamenAssocie))
            .ToList();
    }
}
