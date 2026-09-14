using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Recus.Queries.ObtenirRecus;

public sealed class ObtenirRecusHandler : IRequestHandler<ObtenirRecusQuery, IReadOnlyList<RecuDto>>
{
    private readonly IRecuRepository _recus;

    public ObtenirRecusHandler(IRecuRepository recus) => _recus = recus;

    public async Task<IReadOnlyList<RecuDto>> Handle(ObtenirRecusQuery request, CancellationToken ct)
    {
        var recus = await _recus.ObtenirTousAsync(request.EtablissementId, ct);
        return recus.Select(r => new RecuDto(
            r.Id, r.NumeroRecu, r.EleveId, r.PaiementId, r.Montant, r.Motif, r.DateEmission, r.EmisPar, r.Annule, r.MotifAnnulation)).ToList();
    }
}
