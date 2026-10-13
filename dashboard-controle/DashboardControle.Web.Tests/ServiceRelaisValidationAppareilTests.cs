using System.Net;
using DashboardControle.Web.Services;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Xunit;

namespace DashboardControle.Web.Tests;

public class ServiceRelaisValidationAppareilTests
{
    [Fact]
    public async Task ChangerStatutAsync_envoie_la_cle_secrete_et_le_bon_corps_vers_lurl_attendue()
    {
        var etablissementId = Guid.NewGuid();
        var appareilId = Guid.NewGuid();
        HttpRequestMessage? requeteCapturee = null;
        string? corpsCapture = null;

        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((requete, _) => requeteCapturee = requete)
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.NoContent));

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiDashboardAppareils { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisValidationAppareil(client, options);

        await service.ChangerStatutAsync(etablissementId, appareilId, autoriser: true, CancellationToken.None);

        Assert.NotNull(requeteCapturee);
        corpsCapture = await requeteCapturee!.Content!.ReadAsStringAsync();
        Assert.Equal(HttpMethod.Put, requeteCapturee.Method);
        Assert.Equal("secret-de-test", requeteCapturee.Headers.GetValues("X-Cle-Dashboard-Appareils").Single());
        Assert.Equal(
            $"https://api.exemple.test/api/appareils/{appareilId}/statut-licence/etablissement/{etablissementId}",
            requeteCapturee.RequestUri!.ToString());
        Assert.Contains("\"autoriser\":true", corpsCapture, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChangerStatutAsync_leve_si_lapi_renvoie_une_erreur()
    {
        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var client = new HttpClient(gestionnaire.Object);
        var options = Options.Create(new OptionsApiDashboardAppareils { UrlBase = "https://api.exemple.test", CleSecrete = "secret-de-test" });
        var service = new ServiceRelaisValidationAppareil(client, options);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.ChangerStatutAsync(Guid.NewGuid(), Guid.NewGuid(), autoriser: false, CancellationToken.None));
    }
}
