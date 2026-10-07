using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;

public sealed record AssignerRoleUtilisateurCommand(Guid EtablissementId, Guid UtilisateurId, Guid RoleId, Guid? AttribuePar) : IRequest<Unit>;
