using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Sanctions.Queries.ObtenirSanctions;

public sealed record SanctionDto(
    Guid Id, Guid IncidentId, Guid EleveId, Guid TypeSanctionId, DateTime? DateDebut, DateTime? DateFin,
    StatutSanction Statut, string? MotifAnnulation, Guid? DecidePar, Guid? ValidePar);
