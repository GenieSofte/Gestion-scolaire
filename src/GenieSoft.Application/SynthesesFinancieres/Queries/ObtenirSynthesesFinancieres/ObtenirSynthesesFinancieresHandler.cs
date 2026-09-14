using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;

public sealed class ObtenirSynthesesFinancieresHandler : IRequestHandler<ObtenirSynthesesFinancieresQuery, IReadOnlyList<SyntheseFinanciereEleveDto>>
{
    private readonly ISyntheseFinanciereEleveRepository _syntheses;

    public ObtenirSynthesesFinancieresHandler(ISyntheseFinanciereEleveRepository syntheses) => _syntheses = syntheses;

    public async Task<IReadOnlyList<SyntheseFinanciereEleveDto>> Handle(ObtenirSynthesesFinancieresQuery request, CancellationToken ct)
    {
        var syntheses = await _syntheses.ObtenirTousAsync(request.EtablissementId, ct);
        return syntheses.Select(s => new SyntheseFinanciereEleveDto(s.Id, s.EleveId, s.TotalDu, s.TotalPaye, s.SoldeRestant, s.StatutPaiement)).ToList();
    }
}
