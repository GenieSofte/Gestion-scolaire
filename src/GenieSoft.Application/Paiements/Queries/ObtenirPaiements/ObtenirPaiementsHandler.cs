using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Paiements.Queries.ObtenirPaiements;

public sealed class ObtenirPaiementsHandler : IRequestHandler<ObtenirPaiementsQuery, IReadOnlyList<PaiementDto>>
{
    private readonly IPaiementRepository _paiements;

    public ObtenirPaiementsHandler(IPaiementRepository paiements) => _paiements = paiements;

    public async Task<IReadOnlyList<PaiementDto>> Handle(ObtenirPaiementsQuery request, CancellationToken ct)
    {
        var paiements = await _paiements.ObtenirTousAsync(request.EtablissementId, ct);
        return paiements.Select(p => new PaiementDto(
            p.Id, p.EleveId, p.EcheancierId, p.Montant, p.DatePaiement, p.ModePaiementId, p.ReferenceTransaction, p.RecuId, p.EnregistrePar)).ToList();
    }
}
