using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Résultat de la revalidation d'un identifiant utilisateur persisté
/// (voir <see cref="IServiceSessionPersistante"/>) contre l'état réel du compte
/// en base locale, au moment de la restauration — jamais déduit du seul fait
/// qu'une session a été persistée.</summary>
public enum ResultatRestaurationSession
{
    /// <summary>Session rouverte avec succès.</summary>
    SessionRestauree,

    /// <summary>Le compte existe toujours mais a été désactivé depuis la persistance
    /// de la session — seul cas qui justifie un message visible à l'utilisateur.</summary>
    CompteDesactive,

    /// <summary>Utilisateur introuvable, verrouillé, ou doit changer son mot de passe —
    /// repli silencieux sur l'écran de connexion normal, aucun message affiché.</summary>
    SessionInvalide,
}

/// <summary>Revalide une session persistée contre l'état réel de la base locale — voir
/// <see cref="ServiceAuthLocale"/>, seule implémentation (n'a de sens qu'en local : pas
/// de restauration "en ligne", le jeton JWT n'est de toute façon jamais persisté).</summary>
public interface IServiceRestaurationSessionLocale
{
    Task<ResultatRestaurationSession> RestaurerAsync(Guid utilisateurId, CancellationToken ct);
}
