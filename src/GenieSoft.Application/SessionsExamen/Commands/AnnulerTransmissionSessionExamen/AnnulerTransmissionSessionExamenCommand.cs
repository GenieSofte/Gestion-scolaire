using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AnnulerTransmissionSessionExamen;

public sealed record AnnulerTransmissionSessionExamenCommand(
    Guid EtablissementId, Guid SessionExamenId, Guid? UtilisateurId = null) : IRequest<Unit>;
