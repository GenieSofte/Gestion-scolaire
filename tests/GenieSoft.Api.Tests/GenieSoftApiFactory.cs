using GenieSoft.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Api.Tests;

public sealed class GenieSoftApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("geniesoft_api_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string CleAmorcageDeTest = "cle-amorcage-tests-integration";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);
        builder.UseSetting("LimitationDebit:Amorcage:PermitLimit", "1000");
        builder.UseSetting("LimitationDebit:Amorcage:FenetreMinutes", "10");
        builder.UseSetting("LimitationDebit:Rattachement:PermitLimit", "1000");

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

[CollectionDefinition("Api")]
public sealed class ApiCollection : ICollectionFixture<GenieSoftApiFactory>
{
}
