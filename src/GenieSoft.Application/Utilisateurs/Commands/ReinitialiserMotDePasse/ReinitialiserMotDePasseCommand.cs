using MediatR;

namespace GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;

/// <summary>Même principe que CreerUtilisateurCommand (RAPPORT.md §62) :
/// l'appelant ne fournit plus le mot de passe temporaire, le serveur le
/// génère et le renvoie une seule fois. <paramref name="MotDePasseAdministrateur"/> : le mot de passe de l'administrateur qui agit,
/// revérifié ici — une session restée ouverte ne suffit pas à prendre la main sur un autre compte.</summary>
public sealed record ReinitialiserMotDePasseCommand(Guid EtablissementId, Guid UtilisateurCibleId, Guid AdministrateurId, string MotDePasseAdministrateur)
    : IRequest<ReinitialiserMotDePasseResult>;

/// <param name="MotDePasseTemporaire">Mot de passe généré en clair, à transmettre immédiatement à l'utilisateur — jamais récupérable ensuite.</param>
public sealed record ReinitialiserMotDePasseResult(string MotDePasseTemporaire);
