using System.Collections.Generic;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;

namespace GenieSoft.Client.Services;

/// <summary>Levée quand l'Api refuse ou échoue un appel (hors authentification, voir <see cref="ConnexionEchoueeException"/>).
/// <see cref="CodeHttp"/> porte le code de la réponse quand il est connu (500, 503…) : il permet de distinguer « le serveur a
/// répondu par une erreur » d'une panne de réseau, et de donner au support un code à communiquer.</summary>
public sealed class AppelApiEchoueException(string message, int? codeHttp = null) : Exception(message)
{
    /// <summary>Code HTTP de la réponse en échec, ou null si l'échec ne vient pas d'une réponse (message construit localement).</summary>
    public int? CodeHttp { get; } = codeHttp;
}

/// <summary>
/// Base commune aux services qui appellent l'Api GénieSchool : configure l'url
/// de base une seule fois, joint le jeton de <see cref="SessionUtilisateur"/>
/// à chaque requête authentifiée, et lit le message d'erreur d'une réponse en
/// échec de façon robuste.
/// </summary>
public abstract class ServiceApiBase
{
    /// <summary>Client Http partagé, pointant vers l'Api de ce poste.</summary>
    protected HttpClient Http { get; } = new() { BaseAddress = new Uri(ConfigurationClient.Actuelle.ApiBaseUrl) };

    /// <summary>Construit une requête portant le jeton JWT de la session courante, si elle est ouverte.</summary>
    /// <summary>Attentes entre deux essais quand le serveur répond 502/503/504 : l'hébergeur (Render) endort le serveur inutilisé et répond
    /// ainsi le temps de le redémarrer (une à quelques dizaines de secondes).</summary>
    public static readonly IReadOnlyList<TimeSpan> DelaisReveilServeurParDefaut =
        [TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(12)];

    /// <summary>Envoie, puis renvoie tant que le serveur répond « en cours de démarrage » (502/503/504), au plus une fois par délai.
    /// Les erreurs réseau (HttpRequestException, délai dépassé) remontent telles quelles : un poste sans réseau n'a rien à attendre.</summary>
    protected static async Task<HttpResponseMessage> EnvoyerEnAttendantLeReveilAsync(
        Func<Task<HttpResponseMessage>> envoyer, IReadOnlyList<TimeSpan> delais, CancellationToken ct)
    {
        for (var essai = 0; ; essai++)
        {
            var reponse = await envoyer();
            var enReveil = reponse.StatusCode is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;
            if (!enReveil || essai >= delais.Count) return reponse;

            reponse.Dispose();
            await Task.Delay(delais[essai], ct);
        }
    }

    protected static HttpRequestMessage CreerRequeteAuthentifiee(HttpMethod methode, string chemin)
    {
        var requete = new HttpRequestMessage(methode, chemin);
        if (SessionUtilisateur.Jeton is { } jeton)
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return requete;
    }

    /// <summary>
    /// Extrait un message d'erreur lisible d'une réponse en échec. Le
    /// middleware d'exceptions de l'Api renvoie bien un corps JSON
    /// <c>{"erreur": "..."}</c> — mais un 401/403 émis directement par le
    /// pipeline d'authentification (jeton absent/expiré, avant même
    /// d'atteindre ce middleware) renvoie un corps VIDE : tenter de le
    /// désérialiser comme JSON lève une exception non liée à l'Api et
    /// masquerait la vraie cause. D'où les deux cas traités séparément,
    /// avant même d'essayer de lire un corps.
    /// </summary>
    protected static async Task<string> LireMessageErreurAsync(HttpResponseMessage reponse, CancellationToken ct)
    {
        if (reponse.StatusCode is HttpStatusCode.Unauthorized)
            return "Votre session a expiré ou vous n'êtes pas connecté. Reconnectez-vous.";

        if (reponse.StatusCode is HttpStatusCode.Forbidden)
            return "Vous n'avez pas la permission nécessaire pour cette action.";

        try
        {
            var erreur = await reponse.Content.ReadFromJsonAsync<ReponseErreur>(cancellationToken: ct);
            if (erreur is { Erreur: { Length: > 0 } message })
                return message;
        }
        catch
        {
            // Corps vide ou non-JSON : on retombe sur le message générique ci-dessous.
        }

        return $"L'Api a répondu avec une erreur ({(int)reponse.StatusCode}).";
    }
}
