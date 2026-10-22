using System;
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

/// <summary>Levée quand l'Api refuse l'amorçage (clé invalide, nom d'utilisateur déjà pris, etc.).</summary>
public sealed class AmorcageEchoueException(string message) : Exception(message);

/// <summary>Abstraction de l'amorçage d'un nouvel établissement, portée aujourd'hui par
/// <see cref="ServiceAmorcage"/> (appel HTTP réel) — outil de provisionnement interne
/// GénieSchool, jamais une auto-inscription publique (l'Api exige une clé secrète).</summary>
public interface IAmorcageRepository
{
    Task<AmorcerEtablissementApiResult> AmorcerEtablissementAsync(string cleAmorcage, AmorcerEtablissementApiRequest requete, CancellationToken ct);
}

/// <summary>Appelle l'endpoint d'amorçage de l'Api GénieSchool.</summary>
public sealed class ServiceAmorcage : ServiceApiBase, IAmorcageRepository
{
    public async Task<AmorcerEtablissementApiResult> AmorcerEtablissementAsync(string cleAmorcage, AmorcerEtablissementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = new HttpRequestMessage(HttpMethod.Post, "api/amorcage/etablissement")
        {
            Content = JsonContent.Create(requete),
        };
        httpRequete.Headers.Add("X-Cle-Amorcage", cleAmorcage);

        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
        {
            if (reponse.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new AmorcageEchoueException("Clé d'amorçage incorrecte.");

            throw new AmorcageEchoueException(await LireMessageErreurAsync(reponse, ct));
        }

        return (await reponse.Content.ReadFromJsonAsync<AmorcerEtablissementApiResult>(cancellationToken: ct))!;
    }
}
