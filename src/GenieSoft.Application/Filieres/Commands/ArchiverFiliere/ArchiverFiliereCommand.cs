using MediatR;

namespace GenieSoft.Application.Filieres.Commands.ArchiverFiliere;

public sealed record ArchiverFiliereCommand(Guid EtablissementId, Guid FiliereId, Guid? UtilisateurId) : IRequest<Unit>;
