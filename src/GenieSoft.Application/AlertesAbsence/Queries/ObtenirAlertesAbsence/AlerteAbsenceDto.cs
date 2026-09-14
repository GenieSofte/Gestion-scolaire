using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.AlertesAbsence.Queries.ObtenirAlertesAbsence;

public sealed record AlerteAbsenceDto(Guid Id, Guid EleveId, TypeAlerte TypeAlerte, int? SeuilAtteint, string? Message, StatutAlerte Statut);
