using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.IncidentsDisciplinaires.Queries.ObtenirIncidentsDisciplinaires;

public sealed record IncidentDisciplinaireDto(
    Guid Id, Guid EleveId, Guid? ClasseId, DateTime Date, string? Lieu, Guid TypeIncidentId,
    GraviteIncident? Gravite, string? Description, StatutIncident Statut);
