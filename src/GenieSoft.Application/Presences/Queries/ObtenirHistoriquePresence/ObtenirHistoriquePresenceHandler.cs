using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Presences.Queries.ObtenirHistoriquePresence;

public sealed class ObtenirHistoriquePresenceHandler : IRequestHandler<ObtenirHistoriquePresenceQuery, IReadOnlyList<HistoriquePresenceDto>>
{
    private readonly IPresenceRepository _presences;
    private readonly IHistoriquePresenceRepository _historique;

    public ObtenirHistoriquePresenceHandler(IPresenceRepository presences, IHistoriquePresenceRepository historique)
    {
        _presences = presences;
        _historique = historique;
    }

    public async Task<IReadOnlyList<HistoriquePresenceDto>> Handle(ObtenirHistoriquePresenceQuery request, CancellationToken ct)
    {
        var presence = await _presences.ObtenirParIdAsync(request.PresenceId, request.EtablissementId, ct);
        if (presence is null)
            throw new RessourceReferenceeIntrouvableException("présence");

        var lignes = await _historique.ObtenirParPresenceAsync(request.PresenceId, request.EtablissementId, ct);
        return lignes.Select(h => new HistoriquePresenceDto(
            h.Id, h.PresenceId, h.TypeAction, h.AncienStatut, h.NouveauStatut, h.AncienMotifAbsenceId,
            h.NouveauMotifAbsenceId, h.AncienneJustification, h.NouvelleJustification, h.ModifiePar, h.DateAction)).ToList();
    }
}
