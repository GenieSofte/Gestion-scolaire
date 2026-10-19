using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AnnulerConvocationSessionExamen;

public sealed record AnnulerConvocationSessionExamenCommand(
    Guid EtablissementId, Guid SessionExamenId, Guid? UtilisateurId = null) : IRequest<Unit>;
