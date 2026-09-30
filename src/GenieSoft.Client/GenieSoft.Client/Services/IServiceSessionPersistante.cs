using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de la persistance de session ("Rester connecté sur ce poste",
/// ConnexionView), portée par <see cref="ServiceSessionPersistante"/> (Data Protection
/// sur disque). Jamais le mot de passe ni un jeton : uniquement l'identifiant utilisateur,
/// à revalider en base locale par <see cref="IServiceRestaurationSessionLocale"/> avant
/// d'ouvrir une session — voir le commentaire de tête de ServiceSessionPersistante.</summary>
public interface IServiceSessionPersistante
{
    /// <summary>Persiste l'utilisateur connecté pour les 30 prochains jours.</summary>
    Task EnregistrerAsync(Guid utilisateurId, CancellationToken ct);

    /// <summary>L'identifiant utilisateur persisté, si une session valide (établissement
    /// courant, non expirée) existe — s'efface elle-même silencieusement si le contenu
    /// est corrompu, expiré, ou d'un autre établissement.</summary>
    Task<Guid?> LireAsync(CancellationToken ct);

    /// <summary>Efface toute session persistée sur ce poste (déconnexion explicite, ou
    /// connexion sans cocher "Rester connecté").</summary>
    void Effacer();
}
