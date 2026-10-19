using MediatR;

namespace GenieSoft.Application.Classes.Commands.ReactiverClasse;

public sealed record ReactiverClasseCommand(Guid EtablissementId, Guid ClasseId) : IRequest<Unit>;
