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
    Guid? RoleId, string? RoleNom, bool EstAdministrateurPrincipal = false);

public sealed record TransmettreAdministrationPrincipaleApiRequest(Guid SuccesseurId, string MotDePasse);

/// <summary>Corps de la requête POST /api/utilisateurs (voir backend/README.md, section Utilisateurs). Le mot
/// de passe n'est plus fourni ici depuis le 2026-10-06 (RAPPORT.md §62) — il est généré par le serveur.
/// RoleId obligatoire depuis le 2026-10-07 (audit RBAC).</summary>
public sealed record CreerUtilisateurApiRequest(string NomUtilisateur, string NomComplet, Guid RoleId, string? Telephone, string? Email, Guid? EnseignantId = null);

/// <summary>Corps de la requête PUT /api/utilisateurs/{id}/role.</summary>
public sealed record AssignerRoleUtilisateurApiRequest(Guid RoleId);

/// <summary>Réponse de POST /api/utilisateurs : l'identifiant créé et le mot de passe temporaire généré,
/// à transmettre immédiatement à l'utilisateur — jamais récupérable ensuite.</summary>
public sealed record CreerUtilisateurResultat(Guid Id, string MotDePasseTemporaire);

/// <summary>Réponse de POST /api/utilisateurs/{id}/reinitialiser-mot-de-passe.</summary>
public sealed record ReinitialiserMotDePasseResultat(string MotDePasseTemporaire);

/// <summary>Corps de POST /api/utilisateurs/{id}/reinitialiser-mot-de-passe.</summary>
public sealed record ReinitialiserMotDePasseApiRequest(string MotDePasseAdministrateur);

/// <summary>Réponse de POST /api/utilisateurs/moi/mot-de-passe : le jeton qui remplace celui de la session.</summary>
public sealed record ChangerMotDePasseResultat(string Token);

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

        // L'ancien jeton est révoqué par ce changement : sans reprendre le nouveau, l'appel suivant échouerait en 401. Un serveur pas
        // encore mis à jour répond 204 sans corps (et ne révoque rien) : on garde alors le jeton actuel, qui reste valable.
        if (reponse.StatusCode == System.Net.HttpStatusCode.NoContent) return;
        try
        {
            var resultat = await reponse.Content.ReadFromJsonAsync<ChangerMotDePasseResultat>(cancellationToken: ct);
            if (resultat is { Token.Length: > 0 })
            {
                SessionUtilisateur.RemplacerJeton(resultat.Token);
                await MettreAJourJetonGardeAsync(resultat.Token, ct);
            }
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or NotSupportedException)
        {
            // Corps illisible : le mot de passe est bien changé (réponse de succès), seul le nouveau jeton manque.
        }
    }

    /// <summary>La synchronisation lit le jeton gardé dans la base locale, pas celui de la session : sans cette copie (2026-10-27), elle
    /// continuait avec l'ancien jeton, révoqué par le changement de mot de passe, et échouait jusqu'à la connexion suivante.</summary>
    private static async Task MettreAJourJetonGardeAsync(string jeton, CancellationToken ct)
    {
        if (SessionUtilisateur.UtilisateurId is not { } utilisateurId) return;
        try
        {
            await using var contexte = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            await new GenieSoft.Client.Data.GestionnaireSessionLocale(contexte)
                .EnregistrerAsync(jeton, Configuration.ConfigurationClient.Actuelle.EtablissementId, utilisateurId, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // Même règle qu'à la connexion : le mot de passe est changé, la synchronisation reprendra à la prochaine connexion en ligne.
        }
    }

    /// <summary>Réinitialise le mot de passe d'un utilisateur avec un mot de passe temporaire généré par le serveur.</summary>
    /// <param name="utilisateurId">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="motDePasseAdministrateur">Mot de passe de l'administrateur connecté, revérifié par le serveur.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le mot de passe temporaire généré, à transmettre immédiatement à l'utilisateur.</returns>
    /// <exception cref="AppelApiEchoueException">Mot de passe de l'administrateur incorrect, ou l'Api a refusé ou échoué la requête.</exception>
    public async Task TransmettreAdministrationPrincipaleAsync(Guid successeurId, string motDePasse, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/utilisateurs/moi/transmettre-administration-principale");
        httpRequete.Content = JsonContent.Create(new TransmettreAdministrationPrincipaleApiRequest(successeurId, motDePasse));
        using var reponse = await Http.SendAsync(httpRequete, ct);
        // 400 = mot de passe refusé (à afficher sous le champ) ; 403 = transmission refusée par la règle du serveur.
        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);
    }

    public async Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/utilisateurs/{utilisateurId}/reinitialiser-mot-de-passe");
        httpRequete.Content = JsonContent.Create(new ReinitialiserMotDePasseApiRequest(motDePasseAdministrateur));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        // Le code accompagne le message : 400 = mot de passe de l'administrateur refusé, à afficher sous le champ.
        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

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
