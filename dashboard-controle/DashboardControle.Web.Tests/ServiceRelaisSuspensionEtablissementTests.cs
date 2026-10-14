using System.Net;
using DashboardControle.Web.Services;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Xunit;

namespace DashboardControle.Web.Tests;

public class ServiceRelaisSuspensionEtablissementTests
{
    [Fact]
    public async Task ChangerSuspensionAsync_envoie_la_cle_secrete_et_le_bon_corps_pour_une_suspension()
    {
        var etablissementId = Guid.NewGuid();
        HttpRequestMessage? requeteCapturee = null;

        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((requete, _) => requeteCapturee = requete)
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.NoContent));

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisSuspensionEtablissement(client, options);

        await service.ChangerSuspensionAsync(etablissementId, suspendu: true, motif: "Facture impayee", CancellationToken.None);

        Assert.NotNull(requeteCapturee);
        var corpsCapture = await requeteCapturee!.Content!.ReadAsStringAsync();
        Assert.Equal(HttpMethod.Put, requeteCapturee.Method);
        Assert.Equal("secret-de-test", requeteCapturee.Headers.GetValues("X-Cle-Dashboard-Etablissements").Single());
        Assert.Equal(
            $"https://api.exemple.test/api/etablissements/{etablissementId}/suspension",
            requeteCapturee.RequestUri!.ToString());
        Assert.Contains("\"suspendu\":true", corpsCapture, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"motif\":\"Facture impayee\"", corpsCapture, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChangerSuspensionAsync_envoie_le_bon_corps_pour_une_reactivation()
    {
        HttpRequestMessage? requeteCapturee = null;

        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((requete, _) => requeteCapturee = requete)
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.NoContent));

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisSuspensionEtablissement(client, options);

        await service.ChangerSuspensionAsync(Guid.NewGuid(), suspendu: false, motif: null, CancellationToken.None);

        Assert.NotNull(requeteCapturee);
        var corpsCapture = await requeteCapturee!.Content!.ReadAsStringAsync();
        Assert.Contains("\"suspendu\":false", corpsCapture, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"motif\":null", corpsCapture, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChangerSuspensionAsync_leve_si_lapi_renvoie_une_erreur_401()
    {
        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisSuspensionEtablissement(client, options);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.ChangerSuspensionAsync(Guid.NewGuid(), suspendu: true, motif: "Test", CancellationToken.None));
    }

    [Fact]
    public async Task ChangerSuspensionAsync_leve_si_lapi_renvoie_une_erreur_429()
    {
        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisSuspensionEtablissement(client, options);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.ChangerSuspensionAsync(Guid.NewGuid(), suspendu: false, motif: null, CancellationToken.None));
    }
}
