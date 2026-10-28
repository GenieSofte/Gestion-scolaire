using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Serveur derrière UN relais (Render, audit de sécurité du 2026-10-28, étape 4), avec une limite de connexion basse : 2 essais
/// par adresse. Fabrique dédiée, pour que ces essais n'entament le budget d'aucune autre collection.</summary>
public sealed class RelaisLimitationDebitFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("geniesoft_relais_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string CleAmorcageDeTest = "cle-amorcage-tests-relais";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);
        builder.UseSetting("LimitationDebit:Connexion:PermitLimit", "2");
        builder.UseSetting("LimitationDebit:Connexion:FenetreMinutes", "10");
        builder.UseSetting("Relais:Nombre", "1");
        builder.ConfigureServices(services =>
        {
            var descripteur = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<GenieSoftDbContext>));
            if (descripteur is not null)
                services.Remove(descripteur);
            services.AddDbContext<GenieSoftDbContext>(options => options.UseNpgsql(_conteneur.GetConnectionString()));
        });
    }

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();
        using var portee = Services.CreateScope();
        await portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>().Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("RelaisLimitationDebit")]
public sealed class RelaisLimitationDebitCollection : ICollectionFixture<RelaisLimitationDebitFactory>
{
}

/// <summary>
/// Derrière un relais, toutes les requêtes arrivent de l'adresse du relais : sans lecture de X-Forwarded-For, la limite de connexion était
/// commune à toutes les écoles (30 essais par 5 minutes pour tout le monde, et 30 fausses connexions bloquaient tout le pays). Le relais
/// de Render AJOUTE l'adresse réelle à la fin de l'en-tête sans effacer ce que le visiteur y a écrit : seule la dernière entrée est fiable.
/// </summary>
[Collection("RelaisLimitationDebit")]
public class RelaisLimitationDebitTests
{
    private readonly RelaisLimitationDebitFactory _fabrique;

    public RelaisLimitationDebitTests(RelaisLimitationDebitFactory fabrique) => _fabrique = fabrique;

    /// <summary>Un essai de connexion tel que le relais le transmet : <paramref name="enTete"/> est la valeur de X-Forwarded-For reçue.</summary>
    private async Task<HttpStatusCode> SeConnecterAsync(HttpClient client, string enTete)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new AuthentifierUtilisateurCommand("inconnu", "un-mot-de-passe-quelconque", Guid.NewGuid())),
        };
        requete.Headers.Add("X-Forwarded-For", enTete);
        return (await client.SendAsync(requete)).StatusCode;
    }

    [Fact]
    public async Task Deux_appelants_differents_ont_chacun_leur_limite()
    {
        var client = _fabrique.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, await SeConnecterAsync(client, "41.203.10.1"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SeConnecterAsync(client, "41.203.10.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await SeConnecterAsync(client, "41.203.10.1"));

        // Une autre école, derrière le même relais : pas bloquée par la première.
        Assert.Equal(HttpStatusCode.Unauthorized, await SeConnecterAsync(client, "41.203.20.2"));
    }

    [Fact]
    public async Task Une_adresse_inventee_par_l_attaquant_ne_contourne_pas_la_limite()
    {
        var client = _fabrique.CreateClient();

        // L'attaquant écrit une adresse différente à chaque essai ; le relais ajoute la vraie (41.203.30.3) à la fin.
        Assert.Equal(HttpStatusCode.Unauthorized, await SeConnecterAsync(client, "10.0.0.1, 41.203.30.3"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SeConnecterAsync(client, "10.0.0.2, 41.203.30.3"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await SeConnecterAsync(client, "10.0.0.3, 41.203.30.3"));
    }

    [Fact]
    public async Task Le_diagnostic_renvoie_l_adresse_retenue_et_le_reglage_et_exige_une_connexion()
    {
        var client = _fabrique.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/diagnostic/adresse")).StatusCode);

        var amorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", "École diagnostic", GenieSoft.Domain.Enums.Secteur.Public, "admin.diagnostic", "MotDePasseSolide123!", "Administrateur")),
        };
        amorcage.Headers.Add("X-Cle-Amorcage", RelaisLimitationDebitFactory.CleAmorcageDeTest);
        var etablissement = await (await client.SendAsync(amorcage)).Content.ReadFromJsonAsync<AmorcerEtablissementResult>();
        var connexion = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new AuthentifierUtilisateurCommand("admin.diagnostic", "MotDePasseSolide123!", etablissement!.EtablissementId)),
        };
        connexion.Headers.Add("X-Forwarded-For", "41.203.40.4");
        var session = await (await client.SendAsync(connexion)).Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();

        var requete = new HttpRequestMessage(HttpMethod.Get, "/api/diagnostic/adresse");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        requete.Headers.Add("X-Forwarded-For", "10.9.9.9, 41.203.40.4");
        var adresse = await (await client.SendAsync(requete)).Content.ReadFromJsonAsync<AdresseVueDto>();

        Assert.Equal("41.203.40.4", adresse!.Adresse);
        Assert.Equal(1, adresse.NombreRelais);
        // L'entrée inventée, non retenue, reste visible : c'est ce qui permet de régler "Relais:Nombre" sur l'hébergeur réel.
        Assert.Equal("10.9.9.9", adresse.EnTeteRestant);
    }
}
