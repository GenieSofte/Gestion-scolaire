using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Filieres.Queries.ObtenirFilieres;

public sealed class ObtenirFilieresHandler : IRequestHandler<ObtenirFilieresQuery, IReadOnlyList<FiliereDto>>
{
    private readonly IFiliereRepository _filieres;

    public ObtenirFilieresHandler(IFiliereRepository filieres) => _filieres = filieres;

    public async Task<IReadOnlyList<FiliereDto>> Handle(ObtenirFilieresQuery request, CancellationToken ct)
    {
        var filieres = await _filieres.ObtenirToutesAsync(request.EtablissementId, ct);
        return filieres
            .Select(f => new FiliereDto(f.Id, f.Nom, f.TypeFiliereId))
            .ToList();
    }
}
