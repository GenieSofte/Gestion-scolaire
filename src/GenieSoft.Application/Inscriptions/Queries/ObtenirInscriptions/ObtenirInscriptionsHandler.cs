using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Inscriptions.Queries.ObtenirInscriptions;

public sealed class ObtenirInscriptionsHandler : IRequestHandler<ObtenirInscriptionsQuery, IReadOnlyList<InscriptionDto>>
{
    private readonly IInscriptionRepository _inscriptions;

    public ObtenirInscriptionsHandler(IInscriptionRepository inscriptions) => _inscriptions = inscriptions;

    public async Task<IReadOnlyList<InscriptionDto>> Handle(ObtenirInscriptionsQuery request, CancellationToken ct)
    {
        var inscriptions = await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct);
        return inscriptions
            .Select(i => new InscriptionDto(i.Id, i.EleveId, i.AnneeScolaireId, i.ClasseId, i.TypeInscription, i.StatutInscription))
            .ToList();
    }
}
