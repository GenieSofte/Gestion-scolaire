using MediatR;

namespace GenieSoft.Application.NiveauxClasses.Commands.ArchiverNiveauClasse;

public sealed record ArchiverNiveauClasseCommand(Guid EtablissementId, Guid NiveauClasseId, Guid? UtilisateurId) : IRequest<Unit>;
