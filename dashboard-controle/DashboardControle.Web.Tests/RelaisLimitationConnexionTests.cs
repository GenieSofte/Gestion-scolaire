using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DashboardControle.Web.Tests;

/// <summary>Tableau de bord derrière les relais de Render, avec une limite de connexion basse : 2 essais par adresse. Fabrique dédiée, pour
/// que ces essais n'entament le budget d'aucune autre classe de tests.</summary>
public sealed class RelaisDashboardFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("LimitationDebit:Connexion:PermitLimit", "2");
        builder.UseSetting("Relais:Nombre", "3");
    }
}

/// <summary>
/// Audit de sécurité d'avant le pilote (2026-10-30, S-5). Le tableau de bord gardait le réglage par défaut (un seul relais) alors que
/// Render en place trois devant lui, comme relevé pour l'Api le 2026-10-28 : Cloudflare ajoute l'adresse du visiteur, le répartiteur
/// celle de Cloudflare, le relais local celle du répartiteur. Tous les visiteurs partageaient donc la limite de connexion, et un inconnu
/// envoyant 10 faux mots de passe par minute empêchait le support de se connecter. "Relais:Nombre" = 3 désigne le vrai visiteur.
/// </summary>
public class RelaisLimitationConnexionTests : IClassFixture<RelaisDashboardFactory>
{
    private readonly RelaisDashboardFactory _fabrique;

    public RelaisLimitationConnexionTests(RelaisDashboardFactory fabrique) => _fabrique = fabrique;

    private static string Chaine(string inventee, string visiteur) => $"{inventee},{visiteur},172.70.246.211,10.199.232.241";

    private async Task<HttpStatusCode> OuvrirConnexionAsync(string enTete)
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var requete = new HttpRequestMessage(HttpMethod.Get, "/Connexion");
        requete.Headers.Add("X-Forwarded-For", enTete);
        return (await client.SendAsync(requete)).StatusCode;
    }

    [Fact]
    public async Task Un_inconnu_qui_epuise_sa_limite_ne_bloque_pas_le_support()
    {
        Assert.Equal(HttpStatusCode.OK, await OuvrirConnexionAsync(Chaine("1.2.3.4", "74.244.50.5")));
        Assert.Equal(HttpStatusCode.OK, await OuvrirConnexionAsync(Chaine("1.2.3.5", "74.244.50.5")));
        Assert.Equal(HttpStatusCode.TooManyRequests, await OuvrirConnexionAsync(Chaine("1.2.3.6", "74.244.50.5")));

        // Le support, derrière les mêmes Cloudflare et répartiteur : il a sa propre limite.
        Assert.Equal(HttpStatusCode.OK, await OuvrirConnexionAsync(Chaine("1.2.3.4", "41.203.60.6")));
    }

    [Fact]
    public async Task Une_adresse_inventee_par_l_attaquant_ne_contourne_pas_la_limite()
    {
        Assert.Equal(HttpStatusCode.OK, await OuvrirConnexionAsync(Chaine("10.0.0.1", "74.244.70.7")));
        Assert.Equal(HttpStatusCode.OK, await OuvrirConnexionAsync(Chaine("10.0.0.2", "74.244.70.7")));
        Assert.Equal(HttpStatusCode.TooManyRequests, await OuvrirConnexionAsync(Chaine("10.0.0.3", "74.244.70.7")));
    }
}
