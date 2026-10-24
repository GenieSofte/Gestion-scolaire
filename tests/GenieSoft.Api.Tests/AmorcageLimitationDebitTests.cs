using System.Net;
using System.Net.Http.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Fabrique DÉDIÉE avec une limite de débit volontairement basse — jamais
/// partagée avec GenieSoftApiFactory/la collection "Api" (25 appels existants à
/// l'amorçage dans cette collection, qui ont besoin d'une limite haute pour ne jamais
/// être bloqués — voir GenieSoftApiFactory.ConfigureWebHost).</summary>
public sealed class AmorcageLimitationDebitFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_limitation_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string CleAmorcageDeTest = "cle-amorcage-tests-limitation-debit";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);
        builder.UseSetting("LimitationDebit:Amorcage:PermitLimit", "3");
        builder.UseSetting("LimitationDebit:Amorcage:FenetreMinutes", "10");
        builder.UseSetting("LimitationDebit:Connexion:PermitLimit", "3");
        builder.UseSetting("LimitationDebit:Connexion:FenetreMinutes", "10");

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
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        await contexte.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("AmorcageLimitationDebit")]
public sealed class AmorcageLimitationDebitCollection : ICollectionFixture<AmorcageLimitationDebitFactory>
{
}

[Collection("AmorcageLimitationDebit")]
public class AmorcageLimitationDebitTests
{
    private readonly AmorcageLimitationDebitFactory _fabrique;

    public AmorcageLimitationDebitTests(AmorcageLimitationDebitFactory fabrique) => _fabrique = fabrique;

    private static HttpRequestMessage ConstruireRequete(int suffixe)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École limitation {suffixe}", GenieSoft.Domain.Enums.Secteur.Public,
                $"admin.limitation{suffixe}", "MotDePasseSolide123!", "Administrateur de Test")),
        };
        requete.Headers.Add("X-Cle-Amorcage", AmorcageLimitationDebitFactory.CleAmorcageDeTest);
        return requete;
    }

    [Fact]
    public async Task La_quatrieme_tentative_dans_la_meme_fenetre_est_rejetee_429()
    {
        var client = _fabrique.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            var reponse = await client.SendAsync(ConstruireRequete(i));
            Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        }

        var quatrieme = await client.SendAsync(ConstruireRequete(3));
        Assert.Equal(HttpStatusCode.TooManyRequests, quatrieme.StatusCode);
    }
}
