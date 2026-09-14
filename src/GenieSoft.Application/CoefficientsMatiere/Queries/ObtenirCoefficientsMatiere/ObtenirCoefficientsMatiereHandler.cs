using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CoefficientsMatiere.Queries.ObtenirCoefficientsMatiere;

public sealed class ObtenirCoefficientsMatiereHandler : IRequestHandler<ObtenirCoefficientsMatiereQuery, IReadOnlyList<CoefficientMatiereDto>>
{
    private readonly ICoefficientMatiereRepository _coefficients;

    public ObtenirCoefficientsMatiereHandler(ICoefficientMatiereRepository coefficients) => _coefficients = coefficients;

    public async Task<IReadOnlyList<CoefficientMatiereDto>> Handle(ObtenirCoefficientsMatiereQuery request, CancellationToken ct)
    {
        var coefficients = await _coefficients.ObtenirTousAsync(request.EtablissementId, ct);
        return coefficients
            .Select(c => new CoefficientMatiereDto(c.Id, c.MatiereId, c.NiveauClasseId, c.AnneeScolaireId, c.Coefficient))
            .ToList();
    }
}
