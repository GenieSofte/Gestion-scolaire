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

/// <summary>Fabrique DÉDIÉE à EtablissementsSuspensionController, avec une clé dashboard
/// connue et une limite de débit haute (les tests ci-dessous ne visent pas le 429) — jamais
/// partagée avec GenieSoftApiFactory, qui ne configure pas DashboardEtablissements:CleSecrete
/// (donc y renverrait toujours 401, même avec la bonne en-tête) ni avec
/// EtablissementsSuspensionLimitationDebitFactory ci-dessous (limite volontairement basse,
/// dédiée au test 429 — même raison que AppareilsLicenceLimitationDebitFactory/
/// AmorcageLimitationDebitFactory : le limiteur est partitionné par IP cliente, donc tous les
/// appels d'une même fabrique de test partagent le même budget).</summary>
public sealed class EtablissementsSuspensionFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_etablissements_suspension_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    /// <summary>Identifiant du pays "Niger" seedé par la migration initiale
    /// (InitialCreatePhase0) — réutilisé pour créer un établissement de test sans dépendre
    /// d'un autre mécanisme d'amorçage.</summary>
    private static readonly Guid PaysNigerId = new("00000000-0000-0000-0001-000000000001");

    public const string CleDashboardDeTest = "cle-dashboard-etablissements-tests-integration";

    /// <summary>Établissement de test non suspendu — utilisé par les tests de suspension et
    /// de rejet (401/400).</summary>
    public Guid EtablissementId { get; private set; }

    /// <summary>Établissement de test déjà suspendu — utilisé par le test de
    /// réactivation.</summary>
    public Guid EtablissementSuspenduId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("DashboardEtablissements:CleSecrete", CleDashboardDeTest);
        builder.UseSetting("LimitationDebit:DashboardEtablissements:PermitLimit", "1000");
        builder.UseSetting("LimitationDebit:DashboardEtablissements:FenetreMinutes", "10");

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

        var etablissement = new Etablissement(PaysNigerId, "École EtablissementsSuspensionTests", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var etablissementSuspendu = new Etablissement(PaysNigerId, "École EtablissementsSuspensionTests Suspendue", Secteur.Public);
        etablissementSuspendu.Suspendre("Motif initial de test", DateTime.UtcNow);
        contexte.Etablissements.Add(etablissementSuspendu);

        await contexte.SaveChangesAsync();

        EtablissementId = etablissement.Id;
        EtablissementSuspenduId = etablissementSuspendu.Id;
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("EtablissementsSuspension")]
public sealed class EtablissementsSuspensionCollection : ICollectionFixture<EtablissementsSuspensionFactory>
{
}

[Collection("EtablissementsSuspension")]
public class EtablissementsSuspensionControllerTests
{
    private readonly EtablissementsSuspensionFactory _fabrique;

    public EtablissementsSuspensionControllerTests(EtablissementsSuspensionFactory fabrique) => _fabrique = fabrique;

    private static HttpRequestMessage ConstruireRequete(Guid etablissementId, string? cleDashboard, bool suspendu, string? motif = null)
    {
        var requete = new HttpRequestMessage(HttpMethod.Put, $"/api/etablissements/{etablissementId}/suspension")
        {
            Content = JsonContent.Create(new { Suspendu = suspendu, Motif = motif }),
        };
        if (cleDashboard is not null)
            requete.Headers.Add("X-Cle-Dashboard-Etablissements", cleDashboard);
        return requete;
    }

    [Fact]
    public async Task Retourne_401_si_len_tete_X_Cle_Dashboard_Etablissements_est_absente()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementId, cleDashboard: null, suspendu: true, motif: "Retard de paiement"));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Retourne_401_si_la_cle_est_incorrecte()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementId, cleDashboard: "mauvaise-cle", suspendu: true, motif: "Retard de paiement"));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Retourne_400_si_Suspendu_est_true_sans_motif()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementId, EtablissementsSuspensionFactory.CleDashboardDeTest, suspendu: true, motif: null));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Retourne_204_avec_la_bonne_cle_pour_une_suspension_avec_motif()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementId, EtablissementsSuspensionFactory.CleDashboardDeTest, suspendu: true, motif: "Retard de paiement"));

        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        // Vérifie, au niveau persistance, que la commande a bien atteint le domaine — un
        // test de bout en bout, pas seulement sur le handler isolé.
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var etablissement = await contexte.Etablissements.AsNoTracking().SingleAsync(e => e.Id == _fabrique.EtablissementId);

        Assert.True(etablissement.EstSuspendu);
        Assert.Equal("Retard de paiement", etablissement.MotifSuspension);
    }

    [Fact]
    public async Task Retourne_204_avec_la_bonne_cle_pour_une_reactivation()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.SendAsync(ConstruireRequete(
            _fabrique.EtablissementSuspenduId, EtablissementsSuspensionFactory.CleDashboardDeTest, suspendu: false));

        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var etablissement = await contexte.Etablissements.AsNoTracking().SingleAsync(e => e.Id == _fabrique.EtablissementSuspenduId);

        Assert.False(etablissement.EstSuspendu);
        Assert.Null(etablissement.MotifSuspension);
    }
}

/// <summary>Fabrique DÉDIÉE avec une limite de débit volontairement basse pour le dashboard
/// — jamais partagée avec EtablissementsSuspensionFactory ci-dessus (limite haute, besoin de
/// ne jamais être bloquée par les autres tests) ni avec GenieSoftApiFactory/la collection
/// "Api". Même patron que AppareilsLicenceLimitationDebitFactory/AmorcageLimitationDebitFactory.</summary>
public sealed class EtablissementsSuspensionLimitationDebitFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_etablissements_suspension_limitation_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    private static readonly Guid PaysNigerId = new("00000000-0000-0000-0001-000000000001");

    public const string CleDashboardDeTest = "cle-dashboard-etablissements-tests-limitation-debit";
    public const int LimiteDeTest = 3;

    public Guid EtablissementId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("DashboardEtablissements:CleSecrete", CleDashboardDeTest);
        builder.UseSetting("LimitationDebit:DashboardEtablissements:PermitLimit", LimiteDeTest.ToString());
        builder.UseSetting("LimitationDebit:DashboardEtablissements:FenetreMinutes", "10");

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

        var etablissement = new Etablissement(PaysNigerId, "École EtablissementsSuspensionLimitationDebitTests", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        await contexte.SaveChangesAsync();

        EtablissementId = etablissement.Id;
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("EtablissementsSuspensionLimitationDebit")]
public sealed class EtablissementsSuspensionLimitationDebitCollection : ICollectionFixture<EtablissementsSuspensionLimitationDebitFactory>
{
}

[Collection("EtablissementsSuspensionLimitationDebit")]
public class EtablissementsSuspensionLimitationDebitTests
{
    private readonly EtablissementsSuspensionLimitationDebitFactory _fabrique;

    public EtablissementsSuspensionLimitationDebitTests(EtablissementsSuspensionLimitationDebitFactory fabrique) => _fabrique = fabrique;

    private HttpRequestMessage ConstruireRequete()
    {
        var requete = new HttpRequestMessage(HttpMethod.Put, $"/api/etablissements/{_fabrique.EtablissementId}/suspension")
        {
            // Réactivation à chaque appel : idempotent côté domaine (Etablissement.Reactiver
            // n'a pas de garde contre un double appel), donc sûr à répéter sans effet de
            // bord qui fausserait le test.
            Content = JsonContent.Create(new { Suspendu = false, Motif = (string?)null }),
        };
        requete.Headers.Add("X-Cle-Dashboard-Etablissements", EtablissementsSuspensionLimitationDebitFactory.CleDashboardDeTest);
        return requete;
    }

    [Fact]
    public async Task La_requete_au_dela_de_la_limite_dans_la_meme_fenetre_est_rejetee_429()
    {
        var client = _fabrique.CreateClient();

        for (var i = 0; i < EtablissementsSuspensionLimitationDebitFactory.LimiteDeTest; i++)
        {
            var reponse = await client.SendAsync(ConstruireRequete());
            Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);
        }

        var suivante = await client.SendAsync(ConstruireRequete());
        Assert.Equal(HttpStatusCode.TooManyRequests, suivante.StatusCode);
    }
}
