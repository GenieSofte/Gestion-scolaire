using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

public sealed class OptionsApiDashboardAppareils
{
    public const string Section = "ApiDashboardAppareils";

    public string UrlBase { get; set; } = string.Empty;
    public string CleSecrete { get; set; } = string.Empty;
}

/// <summary>Seule écriture possible sur la licence d'un appareil depuis ce dashboard —
/// relais serveur à serveur vers PUT /api/appareils/{id}/statut-licence/etablissement/
/// {etablissementId}, jamais appelé depuis le navigateur (même garde que
/// ServiceRelaisAmorcage).</summary>
public sealed class ServiceRelaisValidationAppareil
{
    private readonly HttpClient _client;
    private readonly OptionsApiDashboardAppareils _options;

    public ServiceRelaisValidationAppareil(HttpClient client, IOptions<OptionsApiDashboardAppareils> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task ChangerStatutAsync(Guid etablissementId, Guid appareilId, bool autoriser, CancellationToken ct, bool ciblerSecondaire = false)
    {
        var requete = new HttpRequestMessage(
            HttpMethod.Put,
            $"{_options.UrlBase.TrimEnd('/')}/api/appareils/{appareilId}/statut-licence/etablissement/{etablissementId}")
        {
            Content = JsonContent.Create(new { Autoriser = autoriser, CiblerSecondaire = ciblerSecondaire }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Appareils", _options.CleSecrete);

        var reponse = await _client.SendAsync(requete, ct);
        reponse.EnsureSuccessStatusCode();
    }
}
