using System.Text.Json;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SynthesesPeriodeEleve.Queries.ObtenirSynthesesPeriode;

public sealed class ObtenirSynthesesPeriodeHandler : IRequestHandler<ObtenirSynthesesPeriodeQuery, IReadOnlyList<SynthesePeriodeEleveDto>>
{
    private readonly ISynthesePeriodeEleveRepository _syntheses;

    public ObtenirSynthesesPeriodeHandler(ISynthesePeriodeEleveRepository syntheses) => _syntheses = syntheses;

    public async Task<IReadOnlyList<SynthesePeriodeEleveDto>> Handle(ObtenirSynthesesPeriodeQuery request, CancellationToken ct)
    {
        var syntheses = await _syntheses.ObtenirTousAsync(request.EtablissementId, ct);

        return syntheses
            .Where(s => s.ClasseId == request.ClasseId && s.PeriodeId == request.PeriodeId)
            .Select(s => new SynthesePeriodeEleveDto(
                s.Id, s.EleveId, s.PeriodeId, s.ClasseId,
                string.IsNullOrEmpty(s.MoyennesMatieres)
                    ? new Dictionary<Guid, decimal>()
                    : JsonSerializer.Deserialize<Dictionary<Guid, decimal>>(s.MoyennesMatieres)!,
                s.MoyenneGenerale, s.Rang, s.EffectifClasse))
            .ToList();
    }
}
