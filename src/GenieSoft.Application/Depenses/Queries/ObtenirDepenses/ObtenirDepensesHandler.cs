using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Depenses.Queries.ObtenirDepenses;

public sealed class ObtenirDepensesHandler : IRequestHandler<ObtenirDepensesQuery, IReadOnlyList<DepenseDto>>
{
    private readonly IDepenseRepository _depenses;

    public ObtenirDepensesHandler(IDepenseRepository depenses) => _depenses = depenses;

    public async Task<IReadOnlyList<DepenseDto>> Handle(ObtenirDepensesQuery request, CancellationToken ct)
    {
        var depenses = await _depenses.ObtenirTousAsync(request.EtablissementId, ct);
        return depenses.Select(d => new DepenseDto(
            d.Id, d.CategorieDepenseId, d.ModePaiementId, d.Montant, d.DateDepense, d.Fournisseur, d.ReferenceFacture,
            d.CheminJustificatif, d.Description, d.EnregistrePar, d.Annulee, d.MotifAnnulation, d.EnseignantId, d.MoisPaye, d.NombreHeures)).ToList();
    }
}
