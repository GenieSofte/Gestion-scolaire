using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheancier;

public sealed record CreerEcheancierCommand(
    Guid EtablissementId, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null) : IRequest<Guid>;
