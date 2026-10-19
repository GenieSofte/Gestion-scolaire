using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ReactiverMatiere;

public sealed record ReactiverMatiereCommand(Guid EtablissementId, Guid MatiereId) : IRequest<Unit>;
