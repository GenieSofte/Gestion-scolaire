using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.IncidentsDisciplinaires.Commands.CreerIncidentDisciplinaire;

public sealed record CreerIncidentDisciplinaireCommand(
    Guid EtablissementId,
    Guid EleveId,
    Guid TypeIncidentId,
    DateTime Date,
    Guid? ClasseId,
    string? Lieu,
    GraviteIncident? Gravite,
    string? Description) : IRequest<Guid>;
