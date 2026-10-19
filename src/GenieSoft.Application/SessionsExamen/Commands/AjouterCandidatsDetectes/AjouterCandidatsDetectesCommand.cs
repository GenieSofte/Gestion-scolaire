using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.AjouterCandidatsDetectes;

public sealed record AjouterCandidatsDetectesCommand(
    Guid EtablissementId, Guid SessionExamenId, Guid? UtilisateurId = null) : IRequest<int>;
