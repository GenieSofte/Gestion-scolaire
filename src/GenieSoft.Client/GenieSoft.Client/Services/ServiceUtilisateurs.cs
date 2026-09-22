using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un utilisateur tel que renvoyé par GET /api/utilisateurs (voir backend/README.md, section Utilisateurs).</summary>
public sealed record UtilisateurApiDto(Guid Id, string NomUtilisateur, string NomComplet, bool Actif);

/// <summary>Corps de la requête POST /api/utilisateurs (voir backend/README.md, section Utilisateurs).</summary>
public sealed record CreerUtilisateurApiRequest(string NomUtilisateur, string MotDePasse, string NomComplet);

/// <summary>Corps de la requête POST /api/utilisateurs/moi/mot-de-passe.</summary>
public sealed record ChangerMotDePasseApiRequest(string MotDePasseActuel, string NouveauMotDePasse);

/// <summary>Appelle les endpoints de gestion des utilisateurs de l'Api GénieSoft.</summary>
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

    /// <summary>Crée un nouvel utilisateur dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de l'utilisateur à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'utilisateur créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/utilisateurs");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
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
}
