namespace GenieSoft.Contracts.Synchronisation;

public sealed record ResultatChangementDto(Guid IdChangementClient, string Statut, Guid? JournalConflitId, string? Motif = null);
