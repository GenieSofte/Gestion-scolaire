using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Services;

/// <summary>Secteur en entier (0 = Public, 1 = Privé), jamais l'enum GenieSoft.Domain.Enums.Secteur
/// — ce projet n'a aucune référence vers GenieSoft.Domain (voir Tâche 3/5, décorrélation voulue).
/// L'API sérialise déjà cet enum comme un entier par défaut, donc le contrat JSON est identique.</summary>
public sealed record CommandeNouvelEtablissement(
    string CodePays,
    string NomEtablissement,
    int Secteur,
    string NomUtilisateurAdmin,
    string MotDePasseAdmin,
    string NomCompletAdmin);

/// <param name="CodeRattachement">Code à saisir au premier lancement sur chaque poste de l'école ; null si l'Api ne le donne pas encore.</param>
public sealed record ResultatNouvelEtablissement(Guid EtablissementId, Guid UtilisateurId, string? CodeRattachement = null);

/// <summary>Seule écriture autorisée depuis ce dashboard — relais serveur à serveur vers
/// POST /api/amorcage/etablissement, jamais appelé depuis le navigateur (voir Program.cs :
/// cette classe est injectée côté serveur dans NouvelEtablissementModel).</summary>
public sealed class ServiceRelaisAmorcage
{
    private readonly HttpClient _client;
    private readonly OptionsApiAmorcage _options;

    public ServiceRelaisAmorcage(HttpClient client, IOptions<OptionsApiAmorcage> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task<ResultatNouvelEtablissement> CreerAsync(CommandeNouvelEtablissement commande, CancellationToken ct)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, $"{_options.UrlBase.TrimEnd('/')}/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(commande),
        };
        requete.Headers.Add("X-Cle-Amorcage", _options.CleSecrete);

        var reponse = await _client.SendAsync(requete, ct);
        reponse.EnsureSuccessStatusCode();

        return await reponse.Content.ReadFromJsonAsync<ResultatNouvelEtablissement>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Réponse vide de l'API d'amorçage.");
    }
}
