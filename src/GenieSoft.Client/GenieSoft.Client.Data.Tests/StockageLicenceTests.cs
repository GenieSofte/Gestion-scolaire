using Microsoft.Data.Sqlite;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class StockageLicenceTests : IDisposable
{
    private readonly List<string> _fichiers = new();
    private readonly List<GenieSoftLocalDbContext> _contextes = new();

    public void Dispose()
    {
        foreach (var c in _contextes) c.Dispose();
        SqliteConnection.ClearAllPools();
        foreach (var f in _fichiers)
        {
            foreach (var suffixe in new[] { "", "-wal", "-shm", "-journal" })
            {
                if (File.Exists(f + suffixe)) File.Delete(f + suffixe);
            }
        }
    }

    private GenieSoftLocalDbContext CreerBase()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-licence-{Guid.NewGuid()}.db");
        _fichiers.Add(chemin);
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        MigrationsLocales.Appliquer(contexte);
        _contextes.Add(contexte);
        return contexte;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LireAsync_renvoie_null_sur_une_base_neuve()
    {
        var contexte = CreerBase();

        var (statut, derniereConfirmation) = await StockageLicence.LireAsync(contexte, Ct);

        Assert.Null(statut);
        Assert.Null(derniereConfirmation);
    }

    [Fact]
    public async Task EcrireAsync_puis_LireAsync_renvoie_la_valeur_ecrite()
    {
        var contexte = CreerBase();
        var maintenant = new DateTime(2026, 10, 12, 10, 0, 0, DateTimeKind.Utc);

        await StockageLicence.EcrireAsync(contexte, "Autorise", maintenant, Ct);
        var (statut, derniereConfirmation) = await StockageLicence.LireAsync(contexte, Ct);

        Assert.Equal("Autorise", statut);
        Assert.Equal(maintenant, derniereConfirmation);
    }

    [Fact]
    public async Task EcrireAsync_appele_deux_fois_remplace_la_valeur_precedente()
    {
        var contexte = CreerBase();

        await StockageLicence.EcrireAsync(contexte, "EnAttente", DateTime.UtcNow, Ct);
        var maintenant2 = DateTime.UtcNow.AddDays(1);
        await StockageLicence.EcrireAsync(contexte, "Autorise", maintenant2, Ct);

        var (statut, derniereConfirmation) = await StockageLicence.LireAsync(contexte, Ct);
        Assert.Equal("Autorise", statut);
        Assert.Equal(maintenant2, derniereConfirmation);
    }
}
