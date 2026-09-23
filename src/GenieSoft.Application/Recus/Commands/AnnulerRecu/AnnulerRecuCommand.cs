using MediatR;

namespace GenieSoft.Application.Recus.Commands.AnnulerRecu;

public sealed record AnnulerRecuCommand(Guid EtablissementId, Guid RecuId, string MotifAnnulation, Guid? UtilisateurId = null) : IRequest<Unit>;
