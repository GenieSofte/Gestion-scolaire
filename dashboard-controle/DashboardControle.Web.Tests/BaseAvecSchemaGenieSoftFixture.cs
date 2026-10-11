using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace DashboardControle.Web.Tests;

/// <summary>Fixture avec le schéma GenieSoft complet ET le rôle/vue dashboard_lecture (même
/// migration que src/GenieSoft.Infrastructure — voir tests/GenieSoft.Infrastructure.Tests/
/// DashboardLectureRoleTests.cs pour la preuve d'isolation elle-même, pas répétée ici).
/// Référence de test UNIQUEMENT vers GenieSoft.Infrastructure (voir le .csproj) : jamais
/// depuis l'application DashboardControle.Web elle-même.</summary>
public sealed class BaseAvecSchemaGenieSoftFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_dashboard_lecture_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public const string MotDePasseRoleDashboardLecture = "a-changer-immediatement-en-production";

    public string ChaineConnexionSuperutilisateur => _conteneur.GetConnectionString();

    public string ChaineConnexionDashboardLecture
    {
        get
        {
            var constructeur = new NpgsqlConnectionStringBuilder(_conteneur.GetConnectionString())
            {
                Username = "dashboard_lecture",
                Password = MotDePasseRoleDashboardLecture,
            };
            return constructeur.ConnectionString;
        }
    }

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();
        await using var contexte = CreerContexteSuperutilisateur();
        await contexte.Database.MigrateAsync();
    }

    public GenieSoftDbContext CreerContexteSuperutilisateur()
    {
        var options = new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(ChaineConnexionSuperutilisateur)
            .Options;
        return new GenieSoftDbContext(options);
    }

    public Task DisposeAsync() => _conteneur.DisposeAsync().AsTask();
}

[CollectionDefinition("BaseAvecSchemaGenieSoft")]
public sealed class BaseAvecSchemaGenieSoftCollection : ICollectionFixture<BaseAvecSchemaGenieSoftFixture>
{
}
