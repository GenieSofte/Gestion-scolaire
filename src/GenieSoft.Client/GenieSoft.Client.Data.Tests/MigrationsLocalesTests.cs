using GenieSoft.Client.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class MigrationsLocalesTests
{
    private static readonly string[] ColonnesQuarantaine = { "NbTentatives", "DerniereErreur", "EnQuarantaine", "DateQuarantaine" };

    private static string CheminTemporaire() =>
        Path.Combine(Path.GetTempPath(), $"geniesoft-migr-{Guid.NewGuid()}.db");

    private static void Nettoyer(string chemin)
    {
        SqliteConnection.ClearAllPools();
        foreach (var f in new[] { chemin, chemin + "-wal", chemin + "-shm", chemin + "-journal" })
        {
            if (File.Exists(f)) File.Delete(f);
        }
    }

    private static void ExecuterBrut(string chemin, string sql)
    {
        using var cx = new SqliteConnection($"Data Source={chemin}");
        cx.Open();
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static T Scalaire<T>(string chemin, string sql)
    {
        using var cx = new SqliteConnection($"Data Source={chemin}");
        cx.Open();
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        return (T)Convert.ChangeType(cmd.ExecuteScalar()!, typeof(T));
    }

    private static void CreerBaseAncienne(string chemin)
    {
        ExecuterBrut(chemin, """
            CREATE TABLE "changement_sortant" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "NomTable" TEXT NOT NULL,
                "EnregistrementId" TEXT NOT NULL,
                "TypeOperation" TEXT NOT NULL,
                "ChampsJson" TEXT NOT NULL,
                "HorodatagesChampsJson" TEXT NOT NULL,
                "DateEnregistrement" TEXT NOT NULL,
                "EstEnvoye" INTEGER NOT NULL
            );
            INSERT INTO "changement_sortant" VALUES ('11111111-1111-1111-1111-111111111111','eleve','22222222-2222-2222-2222-222222222222','Creation','{}','{}','2026-01-01 00:00:00',0);
            """);
    }

    private static void AppliquerSurFichier(string chemin)
    {
        using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        MigrationsLocales.Appliquer(contexte);
    }

    private static int CompterColonne(string chemin, string table, string colonne) =>
        Scalaire<int>(chemin, $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{colonne}'");

    [Fact]
    public void Base_ancienne_recoit_les_colonnes_de_quarantaine_et_garde_ses_lignes()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            AppliquerSurFichier(chemin);

            foreach (var c in ColonnesQuarantaine)
                Assert.Equal(1, CompterColonne(chemin, "changement_sortant", c));
            Assert.Equal(0, Scalaire<int>(chemin, "SELECT NbTentatives FROM changement_sortant"));
            Assert.Equal(0, Scalaire<int>(chemin, "SELECT EnQuarantaine FROM changement_sortant"));
            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM changement_sortant"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public void Base_neuve_ne_leve_pas_et_ne_duplique_rien()
    {
        var chemin = CheminTemporaire();
        try
        {
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.Database.EnsureCreated();
                MigrationsLocales.Appliquer(contexte);
            }

            foreach (var c in ColonnesQuarantaine)
                Assert.Equal(1, CompterColonne(chemin, "changement_sortant", c));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public void Deux_appels_successifs_le_second_est_sans_effet()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            AppliquerSurFichier(chemin);
            AppliquerSurFichier(chemin);

            foreach (var c in ColonnesQuarantaine)
                Assert.Equal(1, CompterColonne(chemin, "changement_sortant", c));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public async Task Deux_appels_paralleles_sur_base_ancienne_aboutissent_sans_exception()
    {
        for (var essai = 0; essai < 5; essai++)
        {
            var chemin = CheminTemporaire();
            try
            {
                CreerBaseAncienne(chemin);
                using var depart = new ManualResetEventSlim(false);
                var taches = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
                {
                    depart.Wait();
                    AppliquerSurFichier(chemin);
                })).ToArray();
                depart.Set();
                await Task.WhenAll(taches);

                foreach (var c in ColonnesQuarantaine)
                    Assert.Equal(1, CompterColonne(chemin, "changement_sortant", c));
                Assert.Equal(1, CompterColonne(chemin, "parametre_local", "Cle"));
                Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
            }
            finally { Nettoyer(chemin); }
        }
    }

    [Fact]
    public void Table_parametre_local_existe_apres_migration_d_une_base_ancienne()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "parametre_local", "Cle"));
            Assert.Equal(1, CompterColonne(chemin, "parametre_local", "Valeur"));
        }
        finally { Nettoyer(chemin); }
    }
}
