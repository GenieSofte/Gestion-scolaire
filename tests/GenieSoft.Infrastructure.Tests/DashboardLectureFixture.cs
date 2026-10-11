using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

/// <summary>Dédiée aux tests qui ont besoin des migrations RÉELLEMENT appliquées (pas
/// seulement du modèle EF généré par EnsureCreatedAsync, qui ignore tout SQL brut comme
/// CREATE ROLE/CREATE VIEW — voir PostgreSqlFixture pour le contraste). Fixture séparée,
/// jamais partagée avec la collection "PostgreSql" existante, pour ne pas ralentir ni
/// modifier le comportement des tests qui n'ont besoin que du modèle.</summary>
public sealed class DashboardLectureFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_dashboard_test")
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

[CollectionDefinition("PostgreSqlAvecMigrations")]
public sealed class DashboardLectureCollection : ICollectionFixture<DashboardLectureFixture>
{
}
