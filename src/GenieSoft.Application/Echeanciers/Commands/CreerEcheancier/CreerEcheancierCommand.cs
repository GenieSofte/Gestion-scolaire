using MediatR;

namespace GenieSoft.Application.Echeanciers.Commands.CreerEcheancier;

public sealed record CreerEcheancierCommand(
    Guid EtablissementId, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance) : IRequest<Guid>;
