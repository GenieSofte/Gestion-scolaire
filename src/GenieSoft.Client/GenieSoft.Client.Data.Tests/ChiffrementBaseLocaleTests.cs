using GenieSoft.Client.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>
/// Chiffrement au repos de la base locale (RAPPORT.md §28). Couvre la clé
/// (générée une fois, persistée protégée) et la migration en place d'une
/// base préexistante en clair (créée par une version antérieure à ce
/// chantier) vers un fichier chiffré, sans perte de données.
/// </summary>
public class ChiffrementBaseLocaleTests
{
    private static string CreerDossierTemporaire()
    {
        var dossier = Path.Combine(Path.GetTempPath(), $"geniesoft-chiffrement-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [Fact]
    public void ObtenirOuCreerCle_retourne_la_meme_cle_a_chaque_appel()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var premiere = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);
            var seconde = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);

            Assert.Equal(premiere, seconde);
            Assert.True(premiere.Length >= 32, "La clé doit être une valeur non triviale (256 bits encodés en Base64).");
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ObtenirOuCreerCle_genere_des_cles_differentes_pour_des_dossiers_differents()
    {
        var dossierA = CreerDossierTemporaire();
        var dossierB = CreerDossierTemporaire();
        try
        {
            Assert.NotEqual(ChiffrementBaseLocale.ObtenirOuCreerCle(dossierA), ChiffrementBaseLocale.ObtenirOuCreerCle(dossierB));
        }
        finally
        {
            Directory.Delete(dossierA, recursive: true);
            Directory.Delete(dossierB, recursive: true);
        }
    }

    [Fact]
    public async Task ObtenirOuCreerCle_appelee_en_concurrence_sur_un_dossier_neuf_renvoie_toujours_la_meme_cle()
    {
        // Reproduit la course trouvée en revue du correctif du gel de migration (2026-09-30) :
        // sans verrou, plusieurs appels concurrents au tout premier démarrage (avant qu'aucune
        // clé n'existe encore) peuvent chacun générer leur propre clé aléatoire et l'écrire —
        // un appelant migrerait/ouvrirait alors avec une clé différente de celle réellement
        // persistée par un autre thread ("file is not a database" au prochain accès).
        var dossier = CreerDossierTemporaire();
        try
        {
            var appelsConcurrents = Enumerable.Range(0, 8)
                .Select(_ => Task.Run(() => ChiffrementBaseLocale.ObtenirOuCreerCle(dossier)))
                .ToArray();

            var cles = await Task.WhenAll(appelsConcurrents).WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);

            Assert.All(cles, c => Assert.Equal(cles[0], c));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void ObtenirOuCreerCle_ne_stocke_jamais_la_cle_en_clair_sur_disque()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);
            var cheminFichierCle = Directory.GetFiles(dossier, "cle-base-locale.dat").Single();

            Assert.DoesNotContain(cle, File.ReadAllText(cheminFichierCle));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task MigrerVersChiffreSiNecessaire_chiffre_une_base_en_clair_sans_perte_de_donnees()
    {
        var dossier = CreerDossierTemporaire();
        var chemin = Path.Combine(dossier, "geniesoft-local.db");
        try
        {
            // Base créée en clair, comme le faisait toute version antérieure à ce chantier.
            await using (var contexteEnClair = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                await contexteEnClair.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                contexteEnClair.ParametresLocaux.Add(new ParametreLocal("test-cle", "test-valeur"));
                await contexteEnClair.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);
            ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire(chemin, cle);

            // Rouvre chiffrée avec la bonne clé : les données migrées doivent être intactes.
            await using (var contexteChiffre = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin, cle)))
            {
                var parametre = await contexteChiffre.ParametresLocaux.SingleAsync(TestContext.Current.CancellationToken);
                Assert.Equal("test-valeur", parametre.Valeur);
            }

            // Rouvre sans mot de passe (ou avec le mauvais) : le fichier n'est plus lisible comme du SQLite clair.
            await using var contexteSansCle = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            await Assert.ThrowsAsync<SqliteException>(async () =>
                await contexteSansCle.ParametresLocaux.ToListAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void MigrerVersChiffreSiNecessaire_ne_fait_rien_si_le_fichier_nexiste_pas()
    {
        var dossier = CreerDossierTemporaire();
        var chemin = Path.Combine(dossier, "geniesoft-local.db");
        try
        {
            ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire(chemin, "peu-importe");

            Assert.False(File.Exists(chemin));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task MigrerVersChiffreSiNecessaire_appelee_en_concurrence_ne_bloque_jamais_et_ne_corrompt_rien()
    {
        // Reproduit le gel réel constaté en production (2026-09-30) : au premier lancement
        // après ce chantier, une trentaine de Service*Local différents appellent chacun
        // GenieSoftLocalDbContext.OuvrirBaseParDefaut() indépendamment au démarrage — sans
        // verrou, plusieurs appels concurrents tentaient tous de migrer le même fichier en
        // clair vers le chiffré en même temps, chacun avec sa propre connexion SQLite sur
        // le même fichier source, d'où un blocage définitif (processus en état D, CPU ~0%,
        // fichiers .chiffrement-tmp/.chiffrement-tmp-journal orphelins retrouvés sur disque).
        var dossier = CreerDossierTemporaire();
        var chemin = Path.Combine(dossier, "geniesoft-local.db");
        try
        {
            await using (var contexteEnClair = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                await contexteEnClair.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                contexteEnClair.ParametresLocaux.Add(new ParametreLocal("test-cle", "test-valeur"));
                await contexteEnClair.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);

            var appelsConcurrents = Enumerable.Range(0, 8)
                .Select(_ => Task.Run(() => ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire(chemin, cle)))
                .ToArray();

            await Task.WhenAll(appelsConcurrents).WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);

            await using var contexteChiffre = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin, cle));
            var parametre = await contexteChiffre.ParametresLocaux.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal("test-valeur", parametre.Valeur);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public async Task MigrerVersChiffreSiNecessaire_est_sans_effet_si_deja_chiffre()
    {
        var dossier = CreerDossierTemporaire();
        var chemin = Path.Combine(dossier, "geniesoft-local.db");
        var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);
        try
        {
            await using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin, cle)))
            {
                await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                contexte.ParametresLocaux.Add(new ParametreLocal("test-cle", "deja-chiffre"));
                await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Appelée sur une base déjà chiffrée : ne doit rien casser ni rien changer.
            ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire(chemin, cle);

            await using var contexteApres = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin, cle));
            var parametre = await contexteApres.ParametresLocaux.SingleAsync(TestContext.Current.CancellationToken);
            Assert.Equal("deja-chiffre", parametre.Valeur);
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void Une_base_chiffree_sans_cle_est_mise_de_cote_et_une_base_avec_cle_reste()
    {
        // AUDIT W3 : sans ce renommage, une nouvelle clé était générée et la base restait illisible à chaque démarrage.
        var dossier = CreerDossierTemporaire();
        try
        {
            var chemin = Path.Combine(dossier, "geniesoft-local.db");
            File.WriteAllBytes(chemin, new byte[64]);   // ni en-tête SQLite en clair, ni clé : chiffrée par une clé perdue

            var miseDeCote = ChiffrementBaseLocale.MettreDeCoteBaseSansCle(dossier, chemin);

            Assert.NotNull(miseDeCote);
            Assert.False(File.Exists(chemin));
            Assert.True(File.Exists(miseDeCote));

            ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);
            File.WriteAllBytes(chemin, new byte[64]);
            Assert.Null(ChiffrementBaseLocale.MettreDeCoteBaseSansCle(dossier, chemin));
            Assert.True(File.Exists(chemin));
        }
        finally
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    /// <summary>Panne du 2026-12-08 : une écriture coupée laisse un « -journal » ; sur le poste, avec la clé, SQLite n'a pas pu le
    /// rejouer (776, « attempt to write a readonly database ») et l'application ne démarrait plus. Ce test ne recrée pas le 776
    /// (ici la connexion avec clé rejoue seule) ; il garantit que le rejeu sans clé rend une base chiffrée intacte et lisible.</summary>
    [Fact]
    public void Une_ecriture_coupee_est_annulee_et_la_base_chiffree_se_rouvre()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var source = Path.Combine(dossier, "source.db");
            var plantee = Path.Combine(dossier, "plantee.db");
            string Chaine(string chemin) => new SqliteConnectionStringBuilder { DataSource = chemin, Password = "cle-de-test", Pooling = false }.ConnectionString;
            using (var c = new SqliteConnection(Chaine(source)))
            {
                c.Open();
                using var cmd = c.CreateCommand();
                cmd.CommandText = "CREATE TABLE t(v TEXT, p BLOB); INSERT INTO t VALUES ('avant', NULL);"
                    + " WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 500) INSERT INTO t SELECT 'remplissage', randomblob(2000) FROM n;";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "PRAGMA cache_size = 2; BEGIN; UPDATE t SET v = 'coupee', p = randomblob(2000);"; // petit cache : pages écrites en cours de transaction, journal scellé comme lors d'un vrai plantage
                cmd.ExecuteNonQuery();
                // « plantage » au milieu de la transaction : base et journal figés tels quels
                File.Copy(source, plantee);
                File.Copy(source + "-journal", plantee + "-journal");
                cmd.CommandText = "ROLLBACK;";
                cmd.ExecuteNonQuery();
            }

            GenieSoftLocalDbContext.AnnulerEcritureInterrompue(plantee);

            Assert.False(File.Exists(plantee + "-journal"));
            using var relue = new SqliteConnection(Chaine(plantee));
            relue.Open();
            using var lecture = relue.CreateCommand();
            lecture.CommandText = "SELECT v FROM t WHERE rowid = 1";
            Assert.Equal("avant", lecture.ExecuteScalar());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void Un_ecran_lit_la_base_pendant_que_la_synchronisation_ecrit()
    {
        var dossier = CreerDossierTemporaire();
        try
        {
            var chemin = Path.Combine(dossier, "base.db");
            string Chaine(int attente) => new SqliteConnectionStringBuilder { DataSource = chemin, Password = "cle-de-test", Pooling = false, DefaultTimeout = attente }.ConnectionString;
            using (var c = new SqliteConnection(Chaine(30)))
            {
                c.Open();
                using var cmd = c.CreateCommand();
                cmd.CommandText = "CREATE TABLE t(v TEXT, p BLOB);"
                    + " WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 500) INSERT INTO t SELECT 'avant', randomblob(2000) FROM n;";
                cmd.ExecuteNonQuery();
            }

            GenieSoftLocalDbContext.ActiverLecturesSimultanees(chemin, "cle-de-test");
            using (var c = new SqliteConnection(Chaine(30)))
            {
                c.Open();
                using var mode = c.CreateCommand();
                mode.CommandText = "PRAGMA journal_mode";
                Assert.Equal("wal", mode.ExecuteScalar());
            }

            using var ecriture = new SqliteConnection(Chaine(30));
            ecriture.Open();
            using var longue = ecriture.CreateCommand();
            longue.CommandText = "PRAGMA cache_size = 2; BEGIN; UPDATE t SET v = 'pendant', p = randomblob(2000);"; // pages déjà écrites, transaction non finie
            longue.ExecuteNonQuery();

            using var lecteur = new SqliteConnection(Chaine(5));
            lecteur.Open();
            using var lecture = lecteur.CreateCommand();
            lecture.CommandText = "SELECT v FROM t WHERE rowid = 1";
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            Assert.Equal("avant", lecture.ExecuteScalar());
            Assert.True(chrono.ElapsedMilliseconds < 500, $"lecture bloquée {chrono.ElapsedMilliseconds} ms");

            longue.CommandText = "COMMIT;";
            longue.ExecuteNonQuery();
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(dossier, recursive: true);
        }
    }
}
