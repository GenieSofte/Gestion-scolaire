using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.ReferentielPays.Queries.ObtenirReferentielPays;

public sealed class ObtenirReferentielPaysHandler : IRequestHandler<ObtenirReferentielPaysQuery, IReadOnlyList<PaysDto>>
{
    private readonly IPaysRepository _pays;

    public ObtenirReferentielPaysHandler(IPaysRepository pays) => _pays = pays;

    public async Task<IReadOnlyList<PaysDto>> Handle(ObtenirReferentielPaysQuery request, CancellationToken ct)
    {
        var pays = await _pays.ObtenirTousAsync(ct);
        return pays
            .OrderBy(p => p.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Select(p => new PaysDto(
                p.Id, p.Code, p.Nom, p.IntituleEtat, p.DeviseNationale, p.CouleursDrapeau, p.MinistereEducation,
                p.MinistereEnseignementProfessionnel, p.LibelleDirectionRegionale, p.ListeRegions, p.Devise, p.LangueOfficielle,
                p.OrganismeExamens))
            .ToList();
    }
}
