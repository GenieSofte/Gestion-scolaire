using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Eleves.Queries.ObtenirHistoriqueStatutEleve;

public sealed class ObtenirHistoriqueStatutEleveHandler : IRequestHandler<ObtenirHistoriqueStatutEleveQuery, IReadOnlyList<HistoriqueStatutEleveDto>>
{
    private readonly IHistoriqueStatutEleveRepository _journal;

    public ObtenirHistoriqueStatutEleveHandler(IHistoriqueStatutEleveRepository journal) => _journal = journal;

    public async Task<IReadOnlyList<HistoriqueStatutEleveDto>> Handle(ObtenirHistoriqueStatutEleveQuery request, CancellationToken ct)
    {
        var entrees = await _journal.ObtenirTousAsync(request.EleveId, request.EtablissementId, ct);
        return entrees.Select(e => new HistoriqueStatutEleveDto(e.Id, e.EleveId, e.AncienStatut, e.NouveauStatut, e.ChangePar, e.DateCreation)).ToList();
    }
}
