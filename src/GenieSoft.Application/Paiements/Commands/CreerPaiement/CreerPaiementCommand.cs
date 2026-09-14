using MediatR;

namespace GenieSoft.Application.Paiements.Commands.CreerPaiement;

public sealed record CreerPaiementCommand(
    Guid EtablissementId, Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement, Guid ModePaiementId,
    string? ReferenceTransaction, string NumeroRecu, string? MotifRecu, Guid? EnregistrePar) : IRequest<Guid>;
