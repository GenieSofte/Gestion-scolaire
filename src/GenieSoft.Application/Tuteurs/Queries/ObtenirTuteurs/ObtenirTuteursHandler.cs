using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Tuteurs.Queries.ObtenirTuteurs;

public sealed class ObtenirTuteursHandler : IRequestHandler<ObtenirTuteursQuery, IReadOnlyList<TuteurDto>>
{
    private readonly ITuteurRepository _tuteurs;

    public ObtenirTuteursHandler(ITuteurRepository tuteurs) => _tuteurs = tuteurs;

    public async Task<IReadOnlyList<TuteurDto>> Handle(ObtenirTuteursQuery request, CancellationToken ct)
    {
        var tuteurs = await _tuteurs.ObtenirTousAsync(request.EtablissementId, ct);
        return tuteurs.Select(t => new TuteurDto(t.Id, t.Prenom, t.Nom, t.LienParente, t.TelephonePrincipal, t.TelephoneSecondaire, t.EstPayeur)).ToList();
    }
}
