using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ModesPaiement.Queries.ObtenirModesPaiement;

public sealed class ObtenirModesPaiementHandler : IRequestHandler<ObtenirModesPaiementQuery, IReadOnlyList<ModePaiementDto>>
{
    private readonly IModePaiementRepository _modesPaiement;

    public ObtenirModesPaiementHandler(IModePaiementRepository modesPaiement) => _modesPaiement = modesPaiement;

    public async Task<IReadOnlyList<ModePaiementDto>> Handle(ObtenirModesPaiementQuery request, CancellationToken ct)
    {
        var modesPaiement = await _modesPaiement.ObtenirTousAsync(request.EtablissementId, ct);
        return modesPaiement.Select(m => new ModePaiementDto(m.Id, m.Code, m.Libelle, m.Systeme, m.EtablissementId, m.EstSupprime)).ToList();
    }
}
