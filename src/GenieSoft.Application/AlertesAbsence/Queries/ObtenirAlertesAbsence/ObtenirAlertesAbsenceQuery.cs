using MediatR;

namespace GenieSoft.Application.AlertesAbsence.Queries.ObtenirAlertesAbsence;

public sealed record ObtenirAlertesAbsenceQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AlerteAbsenceDto>>;
