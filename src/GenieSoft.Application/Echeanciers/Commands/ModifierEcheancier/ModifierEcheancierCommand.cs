using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.ModifierEcheancier;

public sealed record ModifierEcheancierCommand(
    Guid EtablissementId, Guid EcheancierId, decimal MontantTotal, DateTime? Echeance,
    decimal MontantReduction = 0m, string? MotifReduction = null) : IRequest<Unit>;
