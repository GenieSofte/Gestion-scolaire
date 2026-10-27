using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Corps de la requête POST /api/amorcage/etablissement.</summary>
public sealed record AmorcerEtablissementApiRequest(
    string CodePays, string NomEtablissement, SecteurApi Secteur,
    string NomUtilisateurAdmin, string MotDePasseAdmin, string NomCompletAdmin);

/// <summary>Corps de la réponse 200 de POST /api/amorcage/etablissement.</summary>
public sealed record AmorcerEtablissementApiResult(Guid EtablissementId, Guid UtilisateurId);

/// <summary>Un pays du référentiel proposé à l'amorçage (RAPPORT.md §127.10) : GET /api/amorcage/pays renvoie la fiche complète,
/// seuls le code et le nom servent ici.</summary>
public sealed record PaysAmorcageApiDto(string Code, string Nom);

/// <summary>Levée quand l'Api refuse l'amorçage (clé invalide, nom d'utilisateur déjà pris, etc.).</summary>
public sealed class AmorcageEchoueException(string message) : Exception(message);

/// <summary>Abstraction de l'amorçage d'un nouvel établissement, portée aujourd'hui par
/// <see cref="ServiceAmorcage"/> (appel HTTP réel) — outil de provisionnement interne
/// GénieSchool, jamais une auto-inscription publique (l'Api exige une clé secrète).</summary>
public interface IAmorcageRepository
{
    Task<AmorcerEtablissementApiResult> AmorcerEtablissementAsync(string cleAmorcage, AmorcerEtablissementApiRequest requete, CancellationToken ct);

    /// <summary>Les pays du référentiel, avec la même clé que l'amorçage.</summary>
    Task<IReadOnlyList<PaysAmorcageApiDto>> ObtenirPaysAsync(string cleAmorcage, CancellationToken ct);
}

/// <summary>Appelle l'endpoint d'amorçage de l'Api GénieSchool.</summary>
public sealed class ServiceAmorcage : ServiceApiBase, IAmorcageRepository
{
    private const string MessageServeurInjoignable =
        "Le serveur GénieSchool est injoignable : vérifiez la connexion Internet de ce poste, puis réessayez.";

    public async Task<AmorcerEtablissementApiResult> AmorcerEtablissementAsync(string cleAmorcage, AmorcerEtablissementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = new HttpRequestMessage(HttpMethod.Post, "api/amorcage/etablissement")
        {
            Content = JsonContent.Create(requete),
        };
        httpRequete.Headers.Add("X-Cle-Amorcage", cleAmorcage);

        using var reponse = await EnvoyerAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
        {
            if (reponse.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new AmorcageEchoueException("Clé d'amorçage incorrecte.");

            throw new AmorcageEchoueException(await LireMessageErreurAsync(reponse, ct));
        }

        return (await reponse.Content.ReadFromJsonAsync<AmorcerEtablissementApiResult>(cancellationToken: ct))!;
    }

    public async Task<IReadOnlyList<PaysAmorcageApiDto>> ObtenirPaysAsync(string cleAmorcage, CancellationToken ct)
    {
        using var httpRequete = new HttpRequestMessage(HttpMethod.Get, "api/amorcage/pays");
        httpRequete.Headers.Add("X-Cle-Amorcage", cleAmorcage);

        using var reponse = await EnvoyerAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
        {
            throw new AmorcageEchoueException(reponse.StatusCode switch
            {
                System.Net.HttpStatusCode.Unauthorized => "Clé d'amorçage incorrecte : la liste des pays ne peut pas être affichée.",
                System.Net.HttpStatusCode.TooManyRequests => "Trop de tentatives en peu de temps : patientez quelques minutes puis réessayez.",
                _ => "La liste des pays n'a pas pu être chargée : réessayez dans un instant.",
            });
        }

        return await reponse.Content.ReadFromJsonAsync<List<PaysAmorcageApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Une coupure réseau devient un message clair, jamais une exception technique affichée telle quelle.</summary>
    private async Task<HttpResponseMessage> EnvoyerAsync(HttpRequestMessage requete, CancellationToken ct)
    {
        try
        {
            return await Http.SendAsync(requete, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new AmorcageEchoueException(MessageServeurInjoignable);
        }
    }
}
