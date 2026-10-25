using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasseParSupport;

/// <summary>Récupération assistée (lot 4) : depuis le dashboard GénieSoft, après vérification de l'identité par un canal indépendant, le support
/// réinitialise le mot de passe d'un ADMINISTRATEUR qui a perdu à la fois son mot de passe et ses codes de secours.</summary>
/// <param name="Motif">Pourquoi, et comment l'identité a été vérifiée (10 à 300 caractères) — écrit au journal d'audit de l'établissement.</param>
/// <param name="Operateur">Compte du dashboard qui agit.</param>
public sealed record ReinitialiserMotDePasseParSupportCommand(Guid EtablissementId, Guid UtilisateurId, string Motif, string Operateur)
    : IRequest<ReinitialiserMotDePasseParSupportResult>;

/// <param name="MotDePasseTemporaire">À dicter au titulaire, une seule fois ; jamais relisible.</param>
public sealed record ReinitialiserMotDePasseParSupportResult(string MotDePasseTemporaire, DateTime ExpireLe, string NomUtilisateur, string NomComplet);
