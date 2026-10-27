using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Rattachement d'un poste neuf à son école par son code (2026-10-28) : chaque réponse du serveur donne un message clair.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceRattachementPosteTests : IDisposable
{
    public void Dispose() => ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

    private static ServiceRattachementPoste ServicePointantSur(string url)
    {
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = url });
        return new ServiceRattachementPoste([TimeSpan.Zero, TimeSpan.Zero]);
    }

    [Fact]
    public async Task Un_code_connu_rend_l_ecole()
    {
        var ecole = Guid.NewGuid();
        using var serveur = new FauxServeurHttp(200, "application/json",
            $$"""{"etablissementId":"{{ecole}}","nom":"Complexe Scolaire Le Sahel","ville":"Maradi"}""");

        var trouvee = await ServicePointantSur(serveur.Url).TrouverEcoleAsync("K7PM-4XQ2", TestContext.Current.CancellationToken);

        Assert.Equal(new EcoleRattachement(ecole, "Complexe Scolaire Le Sahel", "Maradi"), trouvee);
    }

    [Theory]
    [InlineData(404, "application/json", """{"erreur":"Aucune école ne correspond à ce code."}""", ServiceRattachementPoste.MessageCodeInconnu)]
    [InlineData(429, "text/plain", "", ServiceRattachementPoste.MessageTropDEssais)]
    [InlineData(500, "text/html", "<html>panne</html>", ServiceAuthentification.MessageServeurIndisponible)]
    public async Task Chaque_refus_du_serveur_donne_un_message_clair(int statut, string type, string corps, string message)
    {
        using var serveur = new FauxServeurHttp(statut, type, corps);

        var erreur = await Assert.ThrowsAsync<RattachementEchoueException>(
            () => ServicePointantSur(serveur.Url).TrouverEcoleAsync("K7PM-4XQ2", TestContext.Current.CancellationToken));

        Assert.Equal(message, erreur.Message);
    }

    [Fact]
    public async Task Un_serveur_qui_se_reveille_est_attendu()
    {
        var ecole = Guid.NewGuid();
        using var serveur = new FauxServeurHttp((503, "text/html", "<html/>"),
            (200, "application/json", $$"""{"etablissementId":"{{ecole}}","nom":"École","ville":null}"""));

        var trouvee = await ServicePointantSur(serveur.Url).TrouverEcoleAsync("K7PM4XQ2", TestContext.Current.CancellationToken);

        Assert.Equal(ecole, trouvee.EtablissementId);
        Assert.Equal(2, serveur.Requetes);
    }

    [Fact]
    public async Task Un_serveur_injoignable_le_dit()
    {
        var erreur = await Assert.ThrowsAsync<RattachementEchoueException>(
            () => ServicePointantSur("http://localhost:1").TrouverEcoleAsync("K7PM4XQ2", TestContext.Current.CancellationToken));

        Assert.Equal(ServiceRattachementPoste.MessageServeurInjoignable, erreur.Message);
    }
}
