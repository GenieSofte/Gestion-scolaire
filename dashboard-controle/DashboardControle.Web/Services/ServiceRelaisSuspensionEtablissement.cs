using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

public sealed class OptionsApiDashboardEtablissements
{
    public const string Section = "ApiDashboardEtablissements";

    public string UrlBase { get; set; } = string.Empty;
    /// <summary>Clé commune, repli de transition quand la clé de la capacité n'est pas posée.</summary>
    public string CleSecrete { get; set; } = string.Empty;

    /// <summary>Une clé par capacité (audit Z6), à l'identique de l'Api.</summary>
    public string CleSuspension { get; set; } = string.Empty;
    public string CleReferentielPays { get; set; } = string.Empty;
    public string CleRecuperation { get; set; } = string.Empty;

    public string CleSuspensionEffective => string.IsNullOrEmpty(CleSuspension) ? CleSecrete : CleSuspension;
    public string CleReferentielPaysEffective => string.IsNullOrEmpty(CleReferentielPays) ? CleSecrete : CleReferentielPays;
    public string CleRecuperationEffective => string.IsNullOrEmpty(CleRecuperation) ? CleSecrete : CleRecuperation;
}

/// <summary>Seule écriture possible sur la suspension d'un établissement depuis ce
/// dashboard — relais serveur à serveur vers PUT /api/etablissements/{id}/suspension,
/// jamais appelé depuis le navigateur (même garde que ServiceRelaisValidationAppareil).</summary>
public sealed class ServiceRelaisSuspensionEtablissement
{
    private readonly HttpClient _client;
    private readonly OptionsApiDashboardEtablissements _options;

    public ServiceRelaisSuspensionEtablissement(HttpClient client, IOptions<OptionsApiDashboardEtablissements> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task ChangerSuspensionAsync(Guid etablissementId, bool suspendu, string? motif, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(
            HttpMethod.Put,
            $"{_options.UrlBase.TrimEnd('/')}/api/etablissements/{etablissementId}/suspension")
        {
            Content = JsonContent.Create(new { Suspendu = suspendu, Motif = motif }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Etablissements", _options.CleSuspensionEffective);

        var reponse = await _client.SendAsync(requete, ct);
        reponse.EnsureSuccessStatusCode();
    }
}
