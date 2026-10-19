using MediatR;

namespace GenieSoft.Application.Classes.Commands.ArchiverClasse;

public sealed record ArchiverClasseCommand(Guid EtablissementId, Guid ClasseId, Guid? UtilisateurId) : IRequest<Unit>;
