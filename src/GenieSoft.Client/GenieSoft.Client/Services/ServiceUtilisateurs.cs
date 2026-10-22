using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un utilisateur tel que renvoyé par GET /api/utilisateurs (voir backend/README.md, section Utilisateurs).</summary>
public sealed record UtilisateurApiDto(
    Guid Id, string NomUtilisateur, string NomComplet, bool Actif,
    string? Telephone, string? Email, DateTime? DerniereConnexion, int TentativesEchec, DateTime? VerrouilleJusquA,
    Guid? RoleId, string? RoleNom);

/// <summary>Corps de la requête POST /api/utilisateurs (voir backend/README.md, section Utilisateurs). Le mot
/// de passe n'est plus fourni ici depuis le 2026-10-06 (RAPPORT.md §62) — il est généré par le serveur.
/// RoleId obligatoire depuis le 2026-10-07 (audit RBAC).</summary>
public sealed record CreerUtilisateurApiRequest(string NomUtilisateur, string NomComplet, Guid RoleId, string? Telephone, string? Email);

/// <summary>Corps de la requête PUT /api/utilisateurs/{id}/role.</summary>
public sealed record AssignerRoleUtilisateurApiRequest(Guid RoleId);

/// <summary>Réponse de POST /api/utilisateurs : l'identifiant créé et le mot de passe temporaire généré,
/// à transmettre immédiatement à l'utilisateur — jamais récupérable ensuite.</summary>
public sealed record CreerUtilisateurResultat(Guid Id, string MotDePasseTemporaire);

/// <summary>Réponse de POST /api/utilisateurs/{id}/reinitialiser-mot-de-passe.</summary>
public sealed record ReinitialiserMotDePasseResultat(string MotDePasseTemporaire);

/// <summary>Corps de la requête POST /api/utilisateurs/moi/mot-de-passe.</summary>
public sealed record ChangerMotDePasseApiRequest(string MotDePasseActuel, string NouveauMotDePasse);

/// <summary>Corps de la requête PUT /api/utilisateurs/{id}/statut.</summary>
public sealed record ChangerStatutActifUtilisateurApiRequest(bool Actif);

/// <summary>Appelle les endpoints de gestion des utilisateurs de l'Api GénieSchool.</summary>
public sealed class ServiceUtilisateurs : ServiceApiBase, IUtilisateurRepository
{
    /// <summary>Liste les utilisateurs de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/utilisateurs");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<UtilisateurApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée un nouvel utilisateur dans l'établissement du poste courant, avec un mot de passe
    /// temporaire généré par le serveur.</summary>
    /// <param name="requete">Les données de l'utilisateur à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant créé et le mot de passe temporaire généré.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/utilisateurs");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<CreerUtilisateurResultat>(cancellationToken: ct)
            ?? throw new AppelApiEchoueException("Réponse de création d'utilisateur invalide.");
    }

    /// <summary>Change le mot de passe du compte actuellement connecté.</summary>
    /// <param name="requete">Le mot de passe actuel et le nouveau mot de passe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">Mot de passe actuel incorrect, ou l'Api a échoué.</exception>
    public async Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/utilisateurs/moi/mot-de-passe");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Réinitialise le mot de passe d'un utilisateur avec un mot de passe temporaire généré par le serveur.</summary>
    /// <param name="utilisateurId">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le mot de passe temporaire généré, à transmettre immédiatement à l'utilisateur.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/utilisateurs/{utilisateurId}/reinitialiser-mot-de-passe");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        var resultat = await reponse.Content.ReadFromJsonAsync<ReinitialiserMotDePasseResultat>(cancellationToken: ct)
            ?? throw new AppelApiEchoueException("Réponse de réinitialisation invalide.");
        return resultat.MotDePasseTemporaire;
    }

    /// <summary>Active ou désactive un utilisateur.</summary>
    /// <param name="utilisateurId">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="actif">Nouveau statut actif (true) ou désactivé (false).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/utilisateurs/{utilisateurId}/statut");
        httpRequete.Content = JsonContent.Create(new ChangerStatutActifUtilisateurApiRequest(actif));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Attribue (ou remplace) le rôle principal d'un utilisateur.</summary>
    /// <param name="utilisateurId">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="roleId">Identifiant du rôle à attribuer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/utilisateurs/{utilisateurId}/role");
        httpRequete.Content = JsonContent.Create(new AssignerRoleUtilisateurApiRequest(roleId));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
