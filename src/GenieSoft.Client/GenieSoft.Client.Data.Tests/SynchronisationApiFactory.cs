using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Persistence.Commun;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Fabrique d'hôte de test pour la preuve bout-en-bout du moteur de
/// synchronisation — même patron que tests/GenieSoft.Api.Tests/GenieSoftApiFactory
/// (Postgres éphémère via Testcontainers, migré à chaque run), dupliqué ici
/// plutôt que référencé depuis GenieSoft.Client.Data.Tests pour ne pas faire
/// dépendre un projet de test d'un autre.</summary>
public sealed class SynchronisationApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_sync_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string CleAmorcageDeTest = "cle-amorcage-tests-synchronisation";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Client.Data.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);
        // Ce run appelle /api/amorcage/etablissement ~29 fois (une fois par test, voir
        // SynchronisationBoutEnBoutTests.ObtenirClientAuthentifieAsync) dans une seule fenêtre
        // de limitation de débit, puisque cette fabrique est partagée par toute la collection
        // "Synchronisation" (ICollectionFixture) — même raison que GenieSoftApiFactory
        // (tests/GenieSoft.Api.Tests), même correctif.
        builder.UseSetting("LimitationDebit:Amorcage:PermitLimit", "1000");
        builder.UseSetting("LimitationDebit:Amorcage:FenetreMinutes", "10");

        builder.ConfigureServices(services =>
        {
            var descripteur = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<GenieSoftDbContext>));
            if (descripteur is not null)
                services.Remove(descripteur);

            // Ne change QUE la chaîne de connexion (Testcontainers plutôt que
            // la config d'origine) : les intercepteurs doivent rester
            // identiques à AddInfrastructure (src/GenieSoft.Infrastructure/DependencyInjection.cs),
            // sinon JournalisationServeurInterceptor ne journalise plus les
            // écritures serveur pures (ex. /api/amorcage/etablissement) dans
            // ce contexte de test, et HorodatageChampsInterceptor ne
            // tamponne plus DateCreation/DateModification/Version.
            services.AddDbContext<GenieSoftDbContext>(options => options
                .UseNpgsql(_conteneur.GetConnectionString())
                .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor()));
        });
    }

    public async ValueTask InitializeAsync()
    {
        await _conteneur.StartAsync();

        using var portee = Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        await contexte.Database.MigrateAsync();
    }

    // xUnit v3 : IAsyncLifetime hérite son DisposeAsync de IAsyncDisposable
    // (contrairement à v2 où c'était un membre propre à IAsyncLifetime) —
    // WebApplicationFactory<T> implémente déjà IAsyncDisposable ; `new` pour
    // ajouter le nettoyage du conteneur sans court-circuiter le sien.
    public new async ValueTask DisposeAsync()
    {
        await _conteneur.DisposeAsync();
        await base.DisposeAsync();
    }
}

[CollectionDefinition("Synchronisation")]
public sealed class SynchronisationCollection : ICollectionFixture<SynchronisationApiFactory>
{
}
