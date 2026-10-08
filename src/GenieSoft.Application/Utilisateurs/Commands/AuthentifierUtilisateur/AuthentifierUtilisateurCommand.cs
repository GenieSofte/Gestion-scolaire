using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;

public sealed record AuthentifierUtilisateurCommand(string NomUtilisateur, string MotDePasse, Guid EtablissementId)
    : IRequest<AuthentifierUtilisateurResult>;

public sealed record AuthentifierUtilisateurResult(string Token, Guid UtilisateurId, string NomComplet, IReadOnlyList<string> Permissions, bool DoitChangerMotDePasse = false, string? RoleNom = null);
