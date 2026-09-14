using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public string ChaineConnexion => _conteneur.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();
        await using var contexte = CreerContexte();
        await contexte.Database.EnsureCreatedAsync();
    }

    public GenieSoftDbContext CreerContexte()
    {
        var options = new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(ChaineConnexion)
            .Options;
        return new GenieSoftDbContext(options);
    }

    public Task DisposeAsync() => _conteneur.DisposeAsync().AsTask();
}

[CollectionDefinition("PostgreSql")]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>
{
}
