using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

/// <summary>Mot de passe temporaire rendu par l'Api : affiché une seule fois à l'opérateur, jamais stocké par le dashboard.</summary>
public sealed record MotDePasseTemporaireSupport(string MotDePasseTemporaire, DateTime ExpireLe, string NomUtilisateur, string NomComplet);

public enum EchecRecuperation
{
    Aucun,
    CompteRefuse,
    CompteIntrouvable,
    ApiIndisponible,
}

public sealed record ResultatRecuperation(MotDePasseTemporaireSupport? MotDePasse, EchecRecuperation Echec)
{
    public static ResultatRecuperation Echoue(EchecRecuperation echec) => new(null, echec);
}

/// <summary>Récupération assistée d'un administrateur (mot de passe oublié, lot 4) — relais serveur à serveur vers
/// POST /api/etablissements/{id}/administrateurs/{utilisateurId}/reinitialisation-mot-de-passe, avec la même clé que la suspension.
/// Jamais rejoué automatiquement : chaque appel crée un nouveau mot de passe temporaire et une entrée au journal de l'établissement.</summary>
public sealed class ServiceRelaisRecuperationAdministrateur
{
    private readonly HttpClient _client;
    private readonly OptionsApiDashboardEtablissements _options;

    public ServiceRelaisRecuperationAdministrateur(HttpClient client, IOptions<OptionsApiDashboardEtablissements> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task<ResultatRecuperation> ReinitialiserAsync(Guid etablissementId, Guid utilisateurId, string motif, string operateur, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_options.UrlBase.TrimEnd('/')}/api/etablissements/{etablissementId}/administrateurs/{utilisateurId}/reinitialisation-mot-de-passe")
        {
            Content = JsonContent.Create(new { Motif = motif, Operateur = operateur }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Etablissements", _options.CleRecuperationEffective);

        try
        {
            using var reponse = await _client.SendAsync(requete, ct);
            if (reponse.IsSuccessStatusCode)
            {
                var motDePasse = await reponse.Content.ReadFromJsonAsync<MotDePasseTemporaireSupport>(ct);
                return motDePasse is { MotDePasseTemporaire.Length: > 0 }
                    ? new ResultatRecuperation(motDePasse, EchecRecuperation.Aucun)
                    : ResultatRecuperation.Echoue(EchecRecuperation.ApiIndisponible);
            }

            return ResultatRecuperation.Echoue(reponse.StatusCode switch
            {
                HttpStatusCode.BadRequest => EchecRecuperation.CompteRefuse,
                HttpStatusCode.NotFound => EchecRecuperation.CompteIntrouvable,
                _ => EchecRecuperation.ApiIndisponible,
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (ct.IsCancellationRequested) throw;
            return ResultatRecuperation.Echoue(EchecRecuperation.ApiIndisponible);
        }
    }
}
