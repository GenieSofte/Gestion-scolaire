using MediatR;

namespace GenieSoft.Application.CoefficientsMatiere.Queries.ObtenirCoefficientsMatiere;

public sealed record ObtenirCoefficientsMatiereQuery(Guid EtablissementId) : IRequest<IReadOnlyList<CoefficientMatiereDto>>;
