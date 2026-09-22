namespace GenieSoft.Application.JournalAudit.Queries.ObtenirJournalAudit;

public sealed record JournalAuditEntreeDto(
    Guid Id, DateTime Horodatage, string NomUtilisateur, string Action, string? Module, string? TypeEntite);
