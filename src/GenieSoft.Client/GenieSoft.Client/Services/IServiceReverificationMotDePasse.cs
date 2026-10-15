using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Issue d'une ré-authentification (RAPPORT.md §93, recommandation 5).</summary>
public enum StatutReverification
{
    /// <summary>Le mot de passe est correct : l'action sensible peut être confirmée.</summary>
    Valide,

    /// <summary>Le mot de passe est incorrect ; <see cref="ResultatReverification.EssaisRestants"/> dit combien d'essais restent.</summary>
    MotDePasseIncorrect,

    /// <summary>Trop d'essais : le compte est verrouillé jusqu'à <see cref="ResultatReverification.VerrouilleJusquA"/>.</summary>
    CompteVerrouille,

    /// <summary>Impossible de vérifier sur ce poste (aucune session, utilisateur absent de la base locale — pas
    /// encore synchronisé —, ou compte désactivé). Ce n'est PAS un mot de passe faux : jamais décompté comme un essai.</summary>
    Indisponible,
}

/// <param name="Statut">Issue de la vérification.</param>
/// <param name="EssaisRestants">Essais restants avant verrouillage (significatif pour <see cref="StatutReverification.MotDePasseIncorrect"/>).</param>
/// <param name="VerrouilleJusquA">Fin du verrouillage, en UTC (significatif pour <see cref="StatutReverification.CompteVerrouille"/>).</param>
public sealed record ResultatReverification(StatutReverification Statut, int EssaisRestants = 0, DateTime? VerrouilleJusquA = null);

/// <summary>Redemande le mot de passe de l'utilisateur DÉJÀ connecté au moment précis d'une action irréversible
/// (« step-up ») plutôt qu'à l'entrée d'un écran. Fonctionne HORS LIGNE : la vérification se fait contre la copie
/// locale du hash, jamais par un appel réseau.</summary>
public interface IServiceReverificationMotDePasse
{
    Task<ResultatReverification> VerifierAsync(string motDePasse, CancellationToken ct);
}
