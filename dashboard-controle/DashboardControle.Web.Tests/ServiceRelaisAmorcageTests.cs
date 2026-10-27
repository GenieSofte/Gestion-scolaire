using System.Net;
using System.Net.Http.Json;
using DashboardControle.Web.Services;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Xunit;

namespace DashboardControle.Web.Tests;

public class ServiceRelaisAmorcageTests
{
    [Fact]
    public async Task CreerAsync_envoie_la_cle_secrete_dans_len_tete_et_renvoie_le_resultat()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        HttpRequestMessage? requeteCapturee = null;

        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((requete, _) => requeteCapturee = requete)
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ResultatNouvelEtablissement(etablissementId, utilisateurId, "K7PM4XQ2")),
            });

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiAmorcage { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisAmorcage(client, options);

        var resultat = await service.CreerAsync(
            new CommandeNouvelEtablissement("NE", "École test", 0, "admin.test", "MotDePasseSolide123!", "Administrateur"),
            CancellationToken.None);

        Assert.Equal(etablissementId, resultat.EtablissementId);
        Assert.Equal("K7PM4XQ2", resultat.CodeRattachement);
        Assert.Equal("secret-de-test", requeteCapturee!.Headers.GetValues("X-Cle-Amorcage").Single());
        Assert.Equal("https://api.exemple.test/api/amorcage/etablissement", requeteCapturee.RequestUri!.ToString());
    }
}
