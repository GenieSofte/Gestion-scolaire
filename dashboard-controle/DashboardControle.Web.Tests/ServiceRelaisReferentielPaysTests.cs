using System.Net;
using System.Text;
using DashboardControle.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Xunit;

namespace DashboardControle.Web.Tests;

public class ServiceRelaisReferentielPaysTests
{
    private static readonly FichePaysEnvoi Fiche = new(
        "Mali", "République du Mali", null, "#14B53A;#FCD116;#CE1126", "Ministère de l'Éducation nationale", null, "AE",
        ["Bamako", "Kayes"], "XOF", "Français", null);

    private static (ServiceRelaisReferentielPays Service, Func<HttpRequestMessage?> Requete) Creer(HttpResponseMessage reponse)
    {
        HttpRequestMessage? capturee = null;
        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((requete, _) => capturee = requete)
            .ReturnsAsync(reponse);
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test/", CleSecrete = "secret-de-test" });
        return (new ServiceRelaisReferentielPays(new HttpClient(gestionnaire.Object), options, NullLogger<ServiceRelaisReferentielPays>.Instance),
            () => capturee);
    }

    private static HttpResponseMessage Reponse(HttpStatusCode statut, string? json = null) =>
        new(statut) { Content = new StringContent(json ?? string.Empty, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task CreerAsync_envoie_la_cle_le_code_et_la_fiche()
    {
        var (service, requete) = Creer(Reponse(HttpStatusCode.OK, "{\"id\":\"8b2f1f0e-0000-0000-0000-000000000001\"}"));

        var resultat = await service.CreerAsync("ML", Fiche, CancellationToken.None);

        Assert.True(resultat.Reussi);
        var envoyee = requete()!;
        Assert.Equal(HttpMethod.Post, envoyee.Method);
        Assert.Equal("https://api.exemple.test/api/referentiel-pays", envoyee.RequestUri!.ToString());
        Assert.Equal("secret-de-test", envoyee.Headers.GetValues("X-Cle-Dashboard-Etablissements").Single());
        var corps = await envoyee.Content!.ReadAsStringAsync();
        Assert.Contains("\"code\":\"ML\"", corps, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"intituleEtat\":\"R\\u00E9publique du Mali\"", corps, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ModifierAsync_vise_le_code_et_rend_le_nombre_d_etablissements_mis_a_jour()
    {
        var (service, requete) = Creer(Reponse(HttpStatusCode.OK, "{\"etablissementsMisAJour\":3}"));

        var resultat = await service.ModifierAsync("NE", Fiche, CancellationToken.None);

        Assert.True(resultat.Reussi);
        Assert.Equal(3, resultat.EtablissementsMisAJour);
        Assert.Equal(HttpMethod.Put, requete()!.Method);
        Assert.Equal("https://api.exemple.test/api/referentiel-pays/NE", requete()!.RequestUri!.ToString());
    }

    [Fact]
    public async Task Une_fiche_refusee_rend_le_message_de_l_api()
    {
        var (service, _) = Creer(Reponse(HttpStatusCode.BadRequest, "{\"erreur\":\"Le nom du pays est obligatoire.\"}"));

        var resultat = await service.CreerAsync("ML", Fiche, CancellationToken.None);

        Assert.False(resultat.Reussi);
        Assert.Equal("Le nom du pays est obligatoire.", resultat.MessageErreur);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "clé de liaison incorrecte")]
    [InlineData(HttpStatusCode.TooManyRequests, "Trop de modifications")]
    [InlineData(HttpStatusCode.NotFound, "n'existe plus")]
    [InlineData(HttpStatusCode.InternalServerError, "rencontré un problème")]
    [InlineData(HttpStatusCode.BadRequest, "un champ est incomplet")]
    public async Task Chaque_refus_a_son_propre_message_sans_detail_technique(HttpStatusCode statut, string extrait)
    {
        var (service, _) = Creer(Reponse(statut, "<html>stack trace</html>"));

        var resultat = await service.ModifierAsync("NE", Fiche, CancellationToken.None);

        Assert.False(resultat.Reussi);
        Assert.Contains(extrait, resultat.MessageErreur);
        Assert.DoesNotContain("stack", resultat.MessageErreur);
    }

    [Fact]
    public async Task Un_serveur_injoignable_donne_un_message_clair()
    {
        var gestionnaire = new Mock<HttpMessageHandler>();
        gestionnaire.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused (api.exemple.test:443)"));
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test", CleSecrete = "s" });
        var service = new ServiceRelaisReferentielPays(new HttpClient(gestionnaire.Object), options, NullLogger<ServiceRelaisReferentielPays>.Instance);

        var resultat = await service.CreerAsync("ML", Fiche, CancellationToken.None);

        Assert.False(resultat.Reussi);
        Assert.StartsWith("Le serveur GénieSchool est injoignable", resultat.MessageErreur);
        Assert.DoesNotContain("refused", resultat.MessageErreur);
    }
}
