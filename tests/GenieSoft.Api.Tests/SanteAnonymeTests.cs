using System.Net;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Audit S1 : la sonde de santé répond sans connexion (Docker, hébergeur, surveillance), sans aucun détail.</summary>
[Collection("Api")]
public sealed class SanteAnonymeTests(GenieSoftApiFactory fabrique)
{
    [Fact]
    public async Task Health_repond_sans_connexion_et_sans_detail()
    {
        using var client = fabrique.CreateClient();

        var reponse = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var corps = await reponse.Content.ReadAsStringAsync();
        Assert.True(corps is "Healthy" or "Degraded", $"Réponse inattendue : {corps}");
    }
}
