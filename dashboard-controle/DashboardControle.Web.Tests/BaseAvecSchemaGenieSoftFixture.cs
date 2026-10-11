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

        // La migration crée désormais le rôle en NOLOGIN (Fix D) — étape manuelle
        // reproduite ici comme le ferait un vrai déploiement (voir le guide de
        // déploiement dans RAPPORT.md/COLLABORATEUR-DEMARRAGE.md).
        //
        // ATTENTION / écart documenté vis-à-vis du correctif proposé : Postgres
        // n'accepte PAS de paramètre bindé dans la clause PASSWORD de ALTER ROLE
        // (Sconst dans sa grammaire, pas une expression) — confirmé en exécutant
        // exactement le ExecuteSqlInterpolatedAsync suggéré, qui échoue avec
        // "42601: syntax error at or near "$1"". On échappe donc le mot de passe
        // via quote_literal() CÔTÉ POSTGRES (dans une vraie requête paramétrée,
        // pas un Replace() manuel en C#) avant de l'interpoler dans l'ALTER ROLE.
        await using var connexionEchappement = new NpgsqlConnection(ChaineConnexionSuperutilisateur);
        await connexionEchappement.OpenAsync();
        await using var commandeEchappement = new NpgsqlCommand("SELECT quote_literal(@mdp)", connexionEchappement);
        commandeEchappement.Parameters.AddWithValue("mdp", MotDePasseRoleDashboardLecture);
        var motDePasseLitteralEchappe = (string)(await commandeEchappement.ExecuteScalarAsync())!;

        // motDePasseLitteralEchappe est déjà un littéral SQL sûr (produit par
        // quote_literal() ci-dessus, pas la valeur brute) : l'avertissement EF1002
        // ne s'applique pas ici, c'est précisément ce que quote_literal() garantit.
#pragma warning disable EF1002
        await contexte.Database.ExecuteSqlRawAsync(
            $"ALTER ROLE dashboard_lecture WITH LOGIN PASSWORD {motDePasseLitteralEchappe}");
#pragma warning restore EF1002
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
