using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Presences.Queries.ObtenirPresences;

public sealed record PresenceDto(
    Guid Id, Guid EleveId, Guid ClasseId, DateTime Date, StatutPresence Statut,
    Guid? MotifAbsenceId, StatutJustification? JustificationStatut, Guid? EnregistrePar, Guid? MatiereId);
