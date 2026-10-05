using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.ArchiverCreneau;

public sealed record ArchiverCreneauCommand(Guid EtablissementId, Guid CreneauId, Guid? UtilisateurId) : IRequest<Unit>;
