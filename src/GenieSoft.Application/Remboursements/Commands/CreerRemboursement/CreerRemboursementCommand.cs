using MediatR;

namespace GenieSoft.Application.Remboursements.Commands.CreerRemboursement;

public sealed record CreerRemboursementCommand(
    Guid EtablissementId, Guid EleveId, decimal Montant, string? Motif, DateTime DateRemboursement, Guid ModePaiementId,
    string? NumeroPiece, Guid? EffectuePar) : IRequest<Guid>;
