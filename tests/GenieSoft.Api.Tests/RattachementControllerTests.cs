using System.Net;
using System.Net.Http.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Rattachement.Queries.TrouverEtablissementParCode;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Rattachement d'un poste neuf à son école par le code affiché au tableau de bord (2026-10-28), sans compte ni jeton.</summary>
[Collection("Api")]
public class RattachementControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public RattachementControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<AmorcerEtablissementResult> CreerEcoleAsync(HttpClient client, string suffixe)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test")),
        };
        requete.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponse = await client.SendAsync(requete);
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<AmorcerEtablissementResult>())!;
    }

    [Fact]
    public async Task Le_code_rendu_a_la_creation_retrouve_l_ecole_sans_jeton()
    {
        var client = _fabrique.CreateClient();
        var ecole = await CreerEcoleAsync(client, "rattachement-1");

        var reponse = await client.GetAsync($"/api/rattachement/{ReglesCodeRattachement.Afficher(ecole.CodeRattachement!)}");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var trouvee = await reponse.Content.ReadFromJsonAsync<EtablissementRattachementDto>();
        Assert.Equal(ecole.EtablissementId, trouvee!.EtablissementId);
        Assert.Equal("École rattachement-1", trouvee.Nom);
    }

    [Fact]
    public async Task Un_code_inconnu_repond_404()
    {
        var reponse = await _fabrique.CreateClient().GetAsync("/api/rattachement/ZZZZ-ZZZZ");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
