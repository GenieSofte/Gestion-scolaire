using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;

public sealed record JournalSynchronisationDto(
    Guid Id, Guid AppareilId, DateTime DebutSync, DateTime? FinSync,
    int? EnregistrementsPousses, int? EnregistrementsTires, StatutSynchronisation Statut);
