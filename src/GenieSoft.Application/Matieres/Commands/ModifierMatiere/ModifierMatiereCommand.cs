using MediatR;

namespace GenieSoft.Application.Matieres.Commands.ModifierMatiere;

public sealed record ModifierMatiereCommand(Guid EtablissementId, Guid MatiereId, string Nom, string? Code) : IRequest<Unit>;
