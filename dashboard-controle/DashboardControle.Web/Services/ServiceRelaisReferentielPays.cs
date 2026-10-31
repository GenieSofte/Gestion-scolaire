using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

/// <summary>Issue d'une écriture du référentiel : réussite (avec, pour une modification, le nombre d'établissements mis à jour)
/// ou message d'échec à montrer tel quel — jamais un message technique.</summary>
public sealed record ResultatRelaisPays(bool Reussi, string? MessageErreur, int EtablissementsMisAJour = 0)
{
    public static ResultatRelaisPays Succes(int etablissementsMisAJour = 0) => new(true, null, etablissementsMisAJour);

    public static ResultatRelaisPays Echec(string message) => new(false, message);
}

/// <summary>Seules écritures du référentiel des pays depuis ce dashboard (RAPPORT.md §127.10) — relais serveur à serveur vers
/// POST /api/referentiel-pays et PUT /api/referentiel-pays/{code}, avec la clé du dashboard des établissements ; jamais
/// appelé depuis le navigateur. La lecture passe par <see cref="ServiceLectureDashboard"/>.</summary>
public sealed class ServiceRelaisReferentielPays
{
    private readonly HttpClient _client;
    private readonly OptionsApiDashboardEtablissements _options;
    private readonly ILogger<ServiceRelaisReferentielPays> _logger;

    public ServiceRelaisReferentielPays(HttpClient client, IOptions<OptionsApiDashboardEtablissements> options, ILogger<ServiceRelaisReferentielPays> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
    }

    public Task<ResultatRelaisPays> CreerAsync(string code, FichePaysEnvoi fiche, CancellationToken ct) =>
        EnvoyerAsync(HttpMethod.Post, "api/referentiel-pays", new { Code = code, Fiche = fiche }, ct);

    public Task<ResultatRelaisPays> ModifierAsync(string code, FichePaysEnvoi fiche, CancellationToken ct) =>
        EnvoyerAsync(HttpMethod.Put, $"api/referentiel-pays/{Uri.EscapeDataString(code)}", fiche, ct);

    private async Task<ResultatRelaisPays> EnvoyerAsync(HttpMethod methode, string chemin, object corps, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(methode, $"{_options.UrlBase.TrimEnd('/')}/{chemin}") { Content = JsonContent.Create(corps) };
        requete.Headers.Add("X-Cle-Dashboard-Etablissements", _options.CleReferentielPaysEffective);

        HttpResponseMessage reponse;
        try
        {
            reponse = await _client.SendAsync(requete, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "API injoignable pour le référentiel des pays ({Chemin})", chemin);
            return ResultatRelaisPays.Echec(
                "Le serveur GénieSchool est injoignable : la fiche n'a pas été enregistrée. Vérifiez la connexion puis réessayez.");
        }

        using (reponse)
        {
            if (reponse.IsSuccessStatusCode)
                return ResultatRelaisPays.Succes(await LireNombreAsync(reponse, ct));

            var messageApi = await LireErreurAsync(reponse, ct);
            _logger.LogWarning("Écriture du référentiel des pays refusée ({Statut}) : {Message}", (int)reponse.StatusCode, messageApi);

            return ResultatRelaisPays.Echec(reponse.StatusCode switch
            {
                HttpStatusCode.BadRequest or HttpStatusCode.Conflict when messageApi is not null => messageApi!,
                HttpStatusCode.BadRequest => "La fiche a été refusée : un champ est incomplet ou mal rempli. Vérifiez-la puis réessayez.",
                HttpStatusCode.Conflict => "Ce pays existe déjà dans le référentiel : modifiez sa fiche au lieu d'en créer une nouvelle.",
                HttpStatusCode.NotFound => "Ce pays n'existe plus dans le référentiel : revenez à la liste des pays.",
                HttpStatusCode.Unauthorized =>
                    "Le serveur GénieSchool a refusé l'accès du dashboard (clé de liaison incorrecte) : contactez l'administrateur technique.",
                HttpStatusCode.TooManyRequests => "Trop de modifications en peu de temps : patientez quelques minutes puis réessayez.",
                _ => "Le serveur GénieSchool a rencontré un problème : la fiche n'a pas été enregistrée. Réessayez dans un instant.",
            });
        }
    }

    private static async Task<string?> LireErreurAsync(HttpResponseMessage reponse, CancellationToken ct)
    {
        try
        {
            using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync(ct));
            return json.RootElement.ValueKind == JsonValueKind.Object
                   && json.RootElement.TryGetProperty("erreur", out var erreur)
                   && erreur.ValueKind == JsonValueKind.String
                ? erreur.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<int> LireNombreAsync(HttpResponseMessage reponse, CancellationToken ct)
    {
        try
        {
            using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync(ct));
            return json.RootElement.ValueKind == JsonValueKind.Object
                   && json.RootElement.TryGetProperty("etablissementsMisAJour", out var nombre)
                   && nombre.TryGetInt32(out var valeur)
                ? valeur
                : 0;
        }
        catch (JsonException)
        {
            return 0;
        }
    }
}
