using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;

public sealed record MarquerCandidatsConvoquesCommand(Guid EtablissementId, Guid SessionExamenId, Guid? UtilisateurId = null) : IRequest<Unit>;
