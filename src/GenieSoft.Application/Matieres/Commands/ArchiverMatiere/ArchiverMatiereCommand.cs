using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ArchiverMatiere;

public sealed record ArchiverMatiereCommand(Guid EtablissementId, Guid MatiereId, Guid? UtilisateurId) : IRequest<Unit>;
