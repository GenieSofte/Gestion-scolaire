namespace GenieSoft.Application.Recus.Queries.ObtenirRecus;

public sealed record RecuDto(
    Guid Id, string NumeroRecu, Guid EleveId, Guid? PaiementId, decimal Montant, string? Motif, DateTime DateEmission,
    Guid? EmisPar, bool Annule, string? MotifAnnulation);
