using MediatR;

namespace GenieSoft.Application.PeriodesFrais.Queries.ObtenirPeriodesFrais;

public sealed record ObtenirPeriodesFraisQuery(Guid? EtablissementId) : IRequest<IReadOnlyList<PeriodeFraisDto>>;
