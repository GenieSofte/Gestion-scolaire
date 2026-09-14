using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;

public sealed record SyntheseFinanciereEleveDto(
    Guid Id, Guid EleveId, decimal TotalDu, decimal TotalPaye, decimal SoldeRestant, StatutPaiementEleve StatutPaiement);
