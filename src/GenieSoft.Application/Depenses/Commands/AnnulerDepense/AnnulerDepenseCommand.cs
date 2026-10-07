using MediatR;

namespace GenieSoft.Application.Depenses.Commands.AnnulerDepense;

public sealed record AnnulerDepenseCommand(Guid EtablissementId, Guid DepenseId, string MotifAnnulation, Guid? UtilisateurId = null) : IRequest<Unit>;
