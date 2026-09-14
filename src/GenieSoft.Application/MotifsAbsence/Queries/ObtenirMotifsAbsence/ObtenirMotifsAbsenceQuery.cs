using MediatR;

namespace GenieSoft.Application.MotifsAbsence.Queries.ObtenirMotifsAbsence;

public sealed record ObtenirMotifsAbsenceQuery(Guid EtablissementId) : IRequest<IReadOnlyList<MotifAbsenceDto>>;
