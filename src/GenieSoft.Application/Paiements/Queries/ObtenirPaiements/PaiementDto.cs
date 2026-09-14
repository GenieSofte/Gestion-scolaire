namespace GenieSoft.Application.Paiements.Queries.ObtenirPaiements;

public sealed record PaiementDto(
    Guid Id, Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement, Guid ModePaiementId,
    string? ReferenceTransaction, Guid? RecuId, Guid? EnregistrePar);
