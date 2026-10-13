using System.Net;
using System.Net.Http.Json;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Fabrique DÉDIÉE à AppareilsLicenceController, avec une clé dashboard connue et
/// une limite de débit haute (les tests ci-dessous ne visent pas le 429) — jamais partagée
/// avec GenieSoftApiFactory, qui ne configure pas DashboardAppareils:CleSecrete (donc y
/// renverrait toujours 401, même avec la bonne en-tête) ni avec
/// AppareilsLicenceLimitationDebitFactory ci-dessous (limite volontairement basse, dédiée au
/// test 429 — même raison que AmorcageLimitationDebitFactory/AmorcageLimitationDebitTests :
/// le limiteur est partitionné par IP cliente, donc tous les appels d'une même fabrique de
/// test partagent le même budget).</summary>
public sealed class AppareilsLicenceFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_appareils_licence_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    /// <summary>Identifiant du pays "Niger" seedé par la migration initiale
    /// (InitialCreatePhase0) — réutilisé pour créer un établissement de test sans dépendre
    /// d'un autre mécanisme d'amorçage.</summary>
    private static readonly Guid PaysNigerId = new("00000000-0000-0000-0001-000000000001");

    public const string CleDashboardDeTest = "cle-dashboard-appareils-tests-integration";

    /// <summary>Établissement de test, créé dans <see cref="InitializeAsync"/>.</summary>
    public Guid EtablissementId { get; private set; }

    /// <summary>Appareil de test sans empreinte secondaire en attente — utilisé par les tests
    /// qui ciblent l'emplacement principal.</summary>
    public Guid AppareilId { get; private set; }

    /// <summary>Appareil de test avec une empreinte secondaire déjà en attente — utilisé par
    /// le test CiblerSecondaire.</summary>
    public Guid AppareilAvecSecondaireId { get; private set; }

    public const string EmpreinteSecondaireDeTest = "empreinte-secondaire-de-test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("DashboardAppareils:CleSecrete", CleDashboardDeTest);
        builder.UseSetting("LimitationDebit:DashboardAppareils:PermitLimit", "1000");
        builder.UseSetting("LimitationDebit:DashboardAppareils:FenetreMinutes", "10");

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

        var etablissement = new Etablissement(PaysNigerId, "École AppareilsLicenceTests", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var appareil = new Appareil(Guid.NewGuid(), etablissement.Id, "Tablette Licence 1", "tablette");
        contexte.Appareils.Add(appareil);

        var appareilAvecSecondaire = new Appareil(Guid.NewGuid(), etablissement.Id, "Tablette Licence 2", "tablette");
        appareilAvecSecondaire.EnregistrerContact("empreinte-principale-de-test", DateTime.UtcNow);
        appareilAvecSecondaire.EnregistrerContact(EmpreinteSecondaireDeTest, DateTime.UtcNow);
        contexte.Appareils.Add(appareilAvecSecondaire);

        await contexte.SaveChangesAsync();

        EtablissementId = etablissement.Id;
        AppareilId = appareil.Id;
        AppareilAvecSecondaireId = appareilAvecSecondaire.Id;
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("AppareilsLicence")]
public sealed class AppareilsLicenceCollection : ICollectionFixture<AppareilsLicenceFactory>
{
}

[Collection("AppareilsLicence")]
public class AppareilsLicenceControllerTests
{
    private readonly AppareilsLicenceFactory _fabrique;

    public AppareilsLicenceControllerTests(AppareilsLicenceFactory fabrique) => _fabrique = fabrique;

    private static HttpRequestMessage ConstruireRequete(Guid etablissementId, Guid appareilId, string? cleDashboard, bool autoriser = true, bool ciblerSecondaire = false)
    {
        var requete = new HttpRequestMessage(HttpMethod.Put, $"/api/appareils/{appareilId}/statut-licence/etablissement/{etablissementId}")
        {
            Content = JsonContent.Create(new { Autoriser = autoriser, CiblerSecondaire = ciblerSecondaire }),
        };
        if (cleDashboard is not null)
            requete.Headers.Add("X-Cle-Dashboard-Appareils", cleDashboard);
        return requete;
    }

    [Fact]
    public async Task Retourne_401_si_len_tete_X_Cle_Dashboard_Appareils_est_absente()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(_fabrique.EtablissementId, _fabrique.AppareilId, cleDashboard: null));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Retourne_401_si_la_cle_est_incorrecte()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(_fabrique.EtablissementId, _fabrique.AppareilId, cleDashboard: "mauvaise-cle"));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Retourne_204_avec_la_bonne_cle()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementId, _fabrique.AppareilId, AppareilsLicenceFactory.CleDashboardDeTest));

        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);
    }

    [Fact]
    public async Task CiblerSecondaire_true_est_transmis_a_la_commande_et_valide_lemplacement_secondaire()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementId, _fabrique.AppareilAvecSecondaireId, AppareilsLicenceFactory.CleDashboardDeTest,
            autoriser: true, ciblerSecondaire: true));

        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        // Vérifie, au niveau persistance, que CiblerSecondaire a bien atteint
        // ChangerStatutLicenceAppareilCommand : valider l'emplacement secondaire promeut son
        // empreinte en empreinte principale (voir Appareil.ValiderSecondaire) — un test de
        // bout en bout, pas seulement sur le handler isolé.
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var appareil = await contexte.Appareils.AsNoTracking().SingleAsync(a => a.Id == _fabrique.AppareilAvecSecondaireId);

        Assert.Equal(AppareilsLicenceFactory.EmpreinteSecondaireDeTest, appareil.EmpreinteMaterielle);
        Assert.Null(appareil.EmpreinteSecondaire);
        Assert.Equal(StatutLicenceAppareil.Autorise, appareil.StatutLicence);
    }
}

/// <summary>Fabrique DÉDIÉE avec une limite de débit volontairement basse pour le dashboard
/// — jamais partagée avec AppareilsLicenceFactory ci-dessus (limite haute, besoin de ne
/// jamais être bloquée par les autres tests) ni avec GenieSoftApiFactory/la collection "Api".
/// Même patron que AmorcageLimitationDebitFactory/AmorcageLimitationDebitTests.</summary>
public sealed class AppareilsLicenceLimitationDebitFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_appareils_licence_limitation_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    private static readonly Guid PaysNigerId = new("00000000-0000-0000-0001-000000000001");

    public const string CleDashboardDeTest = "cle-dashboard-appareils-tests-limitation-debit";
    public const int LimiteDeTest = 3;

    public Guid EtablissementId { get; private set; }
    public Guid AppareilId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("DashboardAppareils:CleSecrete", CleDashboardDeTest);
        builder.UseSetting("LimitationDebit:DashboardAppareils:PermitLimit", LimiteDeTest.ToString());
        builder.UseSetting("LimitationDebit:DashboardAppareils:FenetreMinutes", "10");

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

        var etablissement = new Etablissement(PaysNigerId, "École AppareilsLicenceLimitationDebitTests", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var appareil = new Appareil(Guid.NewGuid(), etablissement.Id, "Tablette Limitation", "tablette");
        contexte.Appareils.Add(appareil);

        await contexte.SaveChangesAsync();

        EtablissementId = etablissement.Id;
        AppareilId = appareil.Id;
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("AppareilsLicenceLimitationDebit")]
public sealed class AppareilsLicenceLimitationDebitCollection : ICollectionFixture<AppareilsLicenceLimitationDebitFactory>
{
}

[Collection("AppareilsLicenceLimitationDebit")]
public class AppareilsLicenceLimitationDebitTests
{
    private readonly AppareilsLicenceLimitationDebitFactory _fabrique;

    public AppareilsLicenceLimitationDebitTests(AppareilsLicenceLimitationDebitFactory fabrique) => _fabrique = fabrique;

    private HttpRequestMessage ConstruireRequete()
    {
        var requete = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/appareils/{_fabrique.AppareilId}/statut-licence/etablissement/{_fabrique.EtablissementId}")
        {
            Content = JsonContent.Create(new { Autoriser = true, CiblerSecondaire = false }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Appareils", AppareilsLicenceLimitationDebitFactory.CleDashboardDeTest);
        return requete;
    }

    [Fact]
    public async Task La_requete_au_dela_de_la_limite_dans_la_meme_fenetre_est_rejetee_429()
    {
        var client = _fabrique.CreateClient();

        for (var i = 0; i < AppareilsLicenceLimitationDebitFactory.LimiteDeTest; i++)
        {
            var reponse = await client.SendAsync(ConstruireRequete());
            Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);
        }

        var suivante = await client.SendAsync(ConstruireRequete());
        Assert.Equal(HttpStatusCode.TooManyRequests, suivante.StatusCode);
    }
}
