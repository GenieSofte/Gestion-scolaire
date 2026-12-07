using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;

public sealed record EcheancierDto(
    Guid Id, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance,
    decimal MontantPaye, decimal Solde, StatutEcheancier Statut,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null,
    EtatEcheancier Etat = EtatEcheancier.Actif);
