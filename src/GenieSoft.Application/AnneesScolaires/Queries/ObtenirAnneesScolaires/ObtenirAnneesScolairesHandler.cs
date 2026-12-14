using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Queries.ObtenirAnneesScolaires;

public sealed class ObtenirAnneesScolairesHandler : IRequestHandler<ObtenirAnneesScolairesQuery, IReadOnlyList<AnneeScolaireDto>>
{
    private readonly IAnneeScolaireRepository _anneesScolaires;

    public ObtenirAnneesScolairesHandler(IAnneeScolaireRepository anneesScolaires) => _anneesScolaires = anneesScolaires;

    public async Task<IReadOnlyList<AnneeScolaireDto>> Handle(ObtenirAnneesScolairesQuery request, CancellationToken ct)
    {
        var anneesScolaires = await _anneesScolaires.ObtenirToutesAsync(request.EtablissementId, ct);
        var datees = ReglesStatutAnnee.Datees(anneesScolaires);
        var aujourdHui = DateTime.UtcNow;
        return anneesScolaires
            .Select(a => new AnneeScolaireDto(a.Id, a.Libelle, a.DateDebut, a.DateFin, ReglesStatutAnnee.Calculer(a.Id, datees, aujourdHui).ToString()))
            .ToList();
    }
}
