using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.AlertesAbsence.Commands.ChangerStatutAlerteAbsence;

public sealed record ChangerStatutAlerteAbsenceCommand(Guid EtablissementId, Guid AlerteId, StatutAlerte NouveauStatut) : IRequest<Unit>;
