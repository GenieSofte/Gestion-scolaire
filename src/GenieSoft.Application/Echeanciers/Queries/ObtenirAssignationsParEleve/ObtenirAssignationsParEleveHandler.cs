using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Echeanciers.Queries.ObtenirAssignationsParEleve;

public sealed class ObtenirAssignationsParEleveHandler : IRequestHandler<ObtenirAssignationsParEleveQuery, IReadOnlyList<AssignationEleveDto>>
{
    private readonly IEleveRepository _eleves;
    private readonly IEcheancierRepository _echeanciers;

    public ObtenirAssignationsParEleveHandler(IEleveRepository eleves, IEcheancierRepository echeanciers)
    {
        _eleves = eleves;
        _echeanciers = echeanciers;
    }

    public async Task<IReadOnlyList<AssignationEleveDto>> Handle(ObtenirAssignationsParEleveQuery request, CancellationToken ct)
    {
        var eleves = await _eleves.ObtenirTousAsync(request.EtablissementId, ct);
        var echeanciers = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
        var nombreParEleve = echeanciers.GroupBy(e => e.EleveId).ToDictionary(g => g.Key, g => g.Count());

        return eleves
            .Where(e => e.Actif)
            .Select(e => new AssignationEleveDto(e.Id, nombreParEleve.GetValueOrDefault(e.Id, 0)))
            .ToList();
    }
}
