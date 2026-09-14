using MediatR;

namespace GenieSoft.Application.Matieres.Commands.CreerMatiere;

public sealed record CreerMatiereCommand(Guid EtablissementId, string Nom, string? Code) : IRequest<Guid>;
