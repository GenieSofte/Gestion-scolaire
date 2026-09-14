using MediatR;

namespace GenieSoft.Application.Recus.Commands.AnnulerRecu;

public sealed record AnnulerRecuCommand(Guid EtablissementId, Guid RecuId, string MotifAnnulation) : IRequest<Unit>;
