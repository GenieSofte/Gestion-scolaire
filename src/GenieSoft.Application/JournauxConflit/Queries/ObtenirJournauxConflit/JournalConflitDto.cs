using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;

public sealed record JournalConflitDto(
    Guid Id, string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id,
    string? DonneesConflit, StatutConflit Statut, DateTime DetecteLe, DateTime? ResoluLe, Guid? ResoluParId);
