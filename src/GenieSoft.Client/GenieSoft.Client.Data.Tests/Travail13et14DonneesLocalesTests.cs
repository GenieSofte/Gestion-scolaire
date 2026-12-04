using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Travaux 13a, 13b et 14a : purge des changements envoyés, copie de la base avant mise à jour, remise en cas d'échec.</summary>
public class Travail13et14DonneesLocalesTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-t13-{Guid.NewGuid()}");

    public Travail13et14DonneesLocalesTests() => Directory.CreateDirectory(_dossier);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_dossier, recursive: true);
    }

    private GenieSoftLocalDbContext CreerBase()
    {
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(Path.Combine(_dossier, "base.db")));
        contexte.Database.EnsureCreated();
        MigrationsLocales.Appliquer(contexte);
        return contexte;
    }

    [Fact]
    public async Task Travail13b_seuls_les_changements_envoyes_depuis_plus_de_30_jours_sont_purges()
    {
        using var contexte = CreerBase();
        var maintenant = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
        ChangementSortant Ajouter(int joursAvant, bool envoye)
        {
            var c = new ChangementSortant("eleve", Guid.NewGuid(), "Creation", "{}", "{}", maintenant.AddDays(-joursAvant));
            if (envoye) c.MarquerEnvoye();
            contexte.ChangementsSortants.Add(c);
            return c;
        }
        var ancienEnvoye = Ajouter(45, envoye: true);
        var recentEnvoye = Ajouter(5, envoye: true);
        var ancienEnAttente = Ajouter(45, envoye: false);
        await contexte.SaveChangesAsync();

        var purges = await MoteurSynchronisation.PurgerEnvoyesAnciensAsync(contexte, maintenant, CancellationToken.None);

        Assert.Equal(1, purges);
        var restants = await contexte.ChangementsSortants.AsNoTracking().Select(c => c.Id).ToListAsync();
        Assert.DoesNotContain(ancienEnvoye.Id, restants);
        Assert.Contains(recentEnvoye.Id, restants);
        Assert.Contains(ancienEnAttente.Id, restants); // jamais une saisie pas encore partie
    }

    [Fact]
    public void Travail14a_la_copie_garde_les_3_dernieres_et_se_remet_a_l_identique()
    {
        var chemin = Path.Combine(_dossier, "geniesoft-local.db");
        File.WriteAllText(chemin, "version-1");

        string? copie = null;
        for (var i = 0; i < 5; i++)
            copie = SauvegardeAvantMigration.Copier(chemin, $"Migration{i}", new DateTime(2026, 12, 4, 10, i, 0));

        var copies = Directory.GetFiles(Path.Combine(_dossier, "sauvegardes"), "avant-migration-*.db");
        Assert.Equal(SauvegardeAvantMigration.NombreGarde, copies.Length);

        File.WriteAllText(chemin, "abimee");
        File.WriteAllText(chemin + "-wal", "wal-abime");
        SauvegardeAvantMigration.Restaurer(copie!, chemin);

        Assert.Equal("version-1", File.ReadAllText(chemin));
        Assert.False(File.Exists(chemin + "-wal")); // un WAL absent de la copie ne doit pas être rejoué sur elle
    }

    [Fact]
    public void Travail14a_pas_de_copie_pour_une_base_qui_n_existe_pas_encore()
    {
        Assert.Null(SauvegardeAvantMigration.Copier(Path.Combine(_dossier, "absente.db"), "X", DateTime.Now));
    }

    [Fact]
    public void Travail14a_le_message_d_echec_est_clair_et_rassurant()
    {
        var ex = new MigrationLocaleEchoueeException(new InvalidOperationException("SQLite Error 1"));
        Assert.Equal("La mise à jour n'a pas pu s'appliquer. Vos données sont intactes. Contactez l'administrateur.", ex.Message);
        Assert.DoesNotContain("SQLite", ex.Message);
    }
}
