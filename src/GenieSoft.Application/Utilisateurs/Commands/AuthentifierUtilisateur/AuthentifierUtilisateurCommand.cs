using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;

public sealed record AuthentifierUtilisateurCommand(string NomUtilisateur, string MotDePasse, Guid EtablissementId)
    : IRequest<AuthentifierUtilisateurResult>;

/// <param name="ReinitialiseParSupportLe">Si le support GénieSchool a réinitialisé ce mot de passe : le poste l'annonce au titulaire.</param>
public sealed record AuthentifierUtilisateurResult(string Token, Guid UtilisateurId, string NomComplet, IReadOnlyList<string> Permissions, bool DoitChangerMotDePasse = false, string? RoleNom = null,
    DateTime? ReinitialiseParSupportLe = null, bool EstEnseignant = false);
