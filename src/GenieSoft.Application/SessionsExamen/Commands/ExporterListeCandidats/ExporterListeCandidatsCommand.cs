using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats;

public sealed record ExporterListeCandidatsCommand(Guid EtablissementId, Guid SessionExamenId, Guid? UtilisateurId = null) : IRequest<Unit>;
