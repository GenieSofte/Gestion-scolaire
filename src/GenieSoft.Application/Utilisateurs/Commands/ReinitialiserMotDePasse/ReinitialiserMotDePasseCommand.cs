using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

/// <summary>Même principe que CreerUtilisateurCommand (RAPPORT.md §62) :
/// l'appelant ne fournit plus le mot de passe temporaire, le serveur le
/// génère et le renvoie une seule fois.</summary>
public sealed record ReinitialiserMotDePasseCommand(Guid EtablissementId, Guid UtilisateurCibleId, Guid AdministrateurId)
    : IRequest<ReinitialiserMotDePasseResult>;

/// <param name="MotDePasseTemporaire">Mot de passe généré en clair, à transmettre immédiatement à l'utilisateur — jamais récupérable ensuite.</param>
public sealed record ReinitialiserMotDePasseResult(string MotDePasseTemporaire);
