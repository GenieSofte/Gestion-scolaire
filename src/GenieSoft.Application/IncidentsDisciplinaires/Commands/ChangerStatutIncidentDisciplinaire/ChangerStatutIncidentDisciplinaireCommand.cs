using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.IncidentsDisciplinaires.Commands.ChangerStatutIncidentDisciplinaire;

public sealed record ChangerStatutIncidentDisciplinaireCommand(Guid EtablissementId, Guid IncidentId, StatutIncident NouveauStatut) : IRequest<Unit>;
