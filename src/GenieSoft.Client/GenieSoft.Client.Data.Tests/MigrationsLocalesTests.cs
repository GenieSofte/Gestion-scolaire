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

    private const string TableUtilisateurAncienne = """
        CREATE TABLE "utilisateur" ("utilisateur_id" TEXT NOT NULL PRIMARY KEY, "nom_utilisateur" TEXT NOT NULL);
        INSERT INTO "utilisateur" VALUES ('33333333-3333-3333-3333-333333333333','a.souley');
        """;

    [Fact]
    public void Base_ancienne_recoit_la_colonne_doit_changer_mot_de_passe_et_garde_ses_utilisateurs()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableUtilisateurAncienne);
            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "utilisateur", "doit_changer_mot_de_passe"));
            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM utilisateur"));
            Assert.Equal(0, Scalaire<int>(chemin, "SELECT doit_changer_mot_de_passe FROM utilisateur"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public void Base_a_la_version_1_monte_au_dernier_palier_sans_rejouer_l_etape_1()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableUtilisateurAncienne);
            // Base marquée version 1 sans les effets de l'étape 1 : si elle était rejouée,
            // parametre_local et les colonnes de quarantaine apparaîtraient.
            ExecuterBrut(chemin, "PRAGMA user_version = 1");

            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "utilisateur", "doit_changer_mot_de_passe"));
            Assert.Equal(0, CompterColonne(chemin, "parametre_local", "Cle"));
            Assert.Equal(0, CompterColonne(chemin, "changement_sortant", "NbTentatives"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public void Base_neuve_contient_la_colonne_doit_changer_mot_de_passe_et_l_etape_2_est_idempotente()
    {
        var chemin = CheminTemporaire();
        try
        {
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.Database.EnsureCreated();
                MigrationsLocales.Appliquer(contexte);
            }
            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "utilisateur", "doit_changer_mot_de_passe"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Base déjà à jour : Appliquer ne doit prendre AUCUN verrou d'écriture.
    /// Un autre lien détient ici un verrou RESERVED (BEGIN IMMEDIATE) — il
    /// laisse passer les lecteurs mais bloque tout second BEGIN IMMEDIATE.
    /// Sans le pré-contrôle hors verrou, l'appel attendrait le délai
    /// d'attente puis lèverait « database is locked ».
    /// </summary>
    [Fact]
    public void Base_deja_a_jour_n_attend_aucun_verrou_d_ecriture()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableUtilisateurAncienne);
            AppliquerSurFichier(chemin);
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));

            using var bloqueur = new SqliteConnection($"Data Source={chemin}");
            bloqueur.Open();
            using (var debut = bloqueur.CreateCommand())
            {
                debut.CommandText = "BEGIN IMMEDIATE";
                debut.ExecuteNonQuery();
            }

            try
            {
                // Délai d'attente court : si un BEGIN IMMEDIATE était tenté, l'échec serait rapide et net.
                var options = new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
                    .UseSqlite($"Data Source={chemin};Foreign Keys=False;Default Timeout=1")
                    .Options;
                using var contexte = new GenieSoftLocalDbContext(options);

                MigrationsLocales.Appliquer(contexte);

                Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
            }
            finally
            {
                using var fin = bloqueur.CreateCommand();
                fin.CommandText = "ROLLBACK";
                fin.ExecuteNonQuery();
            }
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Le pré-contrôle ne doit pas court-circuiter une base en retard : une
    /// version antérieure passe toujours par le verrou et applique ses étapes
    /// — ici l'étape 3 (création de la table stage) et les suivantes, puisque
    /// la version 2 marque déjà les étapes 1 et 2 comme acquises. Version
    /// littérale (et non DerniereVersion - 1) : cette étape reste la 3e quel
    /// que soit le nombre d'étapes ajoutées depuis (ex. étape 4, Tâche 5).
    /// </summary>
    [Fact]
    public void Base_en_retard_applique_toujours_ses_etapes_malgre_le_pre_controle()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableUtilisateurAncienne);
            ExecuterBrut(chemin, "PRAGMA user_version = 2");

            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "stage", "etablissement_id"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Simule une base locale créée avant que Stage ne rejoigne le registre
    /// de synchronisation (Tâche 2) : EnsureCreated() sur une base neuve
    /// crée déjà la table stage (le modèle courant la connaît), donc pour
    /// représenter l'ancien état on la supprime après coup puis on recule
    /// PRAGMA user_version à 2 (juste avant l'étape 3) pour forcer sa
    /// ré-application — version littérale, pas DerniereVersion - 1 : l'étape
    /// 3 reste la 3e quel que soit le nombre d'étapes ajoutées depuis.
    /// </summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_la_table_stage_la_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS stage", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 2", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "stage", "etablissement_id"));
            Assert.Equal(1, CompterColonne(chemin, "stage", "est_supprime"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Simule une base locale créée avant qu'EtablissementTypeEnseignementActif
    /// ne rejoigne le registre de synchronisation (Tâche 5) : EnsureCreated()
    /// sur une base neuve crée déjà la table (le modèle courant la connaît),
    /// donc pour représenter l'ancien état on la supprime après coup puis on
    /// recule PRAGMA user_version pour forcer la ré-application de l'étape 4.
    /// </summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_la_table_etablissement_type_enseignement_actif_la_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS etablissement_type_enseignement_actif", TestContext.Current.CancellationToken);
            // Version littérale (et non DerniereVersion - 1) : cette étape reste la 4e quel
            // que soit le nombre d'étapes ajoutées depuis (ex. étape 5, Tâche 6) — même
            // couplage implicite que pour l'étape 3 (Stage), corrigé ici de la même façon
            // avant même d'être exercé en pratique par la Tâche 6.
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 3", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "etablissement_type_enseignement_actif", "etablissement_id"));
            Assert.Equal(1, CompterColonne(chemin, "etablissement_type_enseignement_actif", "est_supprime"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Simule une base locale créée avant que GrilleTarifaire ne rejoigne le registre
    /// de synchronisation (Tâche 6) : EnsureCreated() sur une base neuve crée déjà la
    /// table (le modèle courant la connaît), donc pour représenter l'ancien état on la
    /// supprime après coup puis on recule PRAGMA user_version à 4 (juste avant l'étape
    /// 5) pour forcer sa ré-application — version littérale, pas DerniereVersion - 1 :
    /// l'étape 5 reste la 5e quel que soit le nombre d'étapes ajoutées depuis.
    /// </summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_la_table_grille_tarifaire_la_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS grille_tarifaire", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 4", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "grille_tarifaire", "etablissement_id"));
            Assert.Equal(1, CompterColonne(chemin, "grille_tarifaire", "est_supprime"));
            Assert.Equal(1, CompterColonne(chemin, "grille_tarifaire", "horodatages_champs"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Simule une base locale créée avant qu'Etablissement ne rejoigne le registre
    /// de synchronisation (Tâche 7, cas particulier — une seule ligne par
    /// établissement) : EnsureCreated() sur une base neuve crée déjà la table (le
    /// modèle courant la connaît), donc pour représenter l'ancien état on la
    /// supprime après coup puis on recule PRAGMA user_version à 5 (juste avant
    /// l'étape 6) pour forcer sa ré-application — version littérale, pas
    /// DerniereVersion - 1 : l'étape 6 reste la 6e quel que soit le nombre
    /// d'étapes ajoutées depuis.
    /// </summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_la_table_etablissement_la_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS etablissement", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 5", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "etablissement", "etablissement_id"));
            Assert.Equal(1, CompterColonne(chemin, "etablissement", "est_supprime"));
            Assert.Equal(1, CompterColonne(chemin, "etablissement", "horodatages_champs"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Bug réel trouvé le 2026-09-28 sur un vrai fichier de poste (renommé
    /// "geniesoft-local.db.bak" pour contourner le blocage, jamais corrigé à
    /// la source jusqu'ici) : sa table `Etablissement` existe avec une
    /// majuscule initiale, pas `etablissement` en minuscules comme partout
    /// ailleurs — un résidu d'un état antérieur à cette convention de
    /// nommage. `CreerTableSiAbsente` vérifie l'existence via
    /// `WHERE name = 'etablissement'` (comparaison de chaîne, sensible à la
    /// casse) : ne trouve rien, tente `CREATE TABLE "etablissement"` — que
    /// SQLite refuse avec `table "etablissement" already exists`, car LUI
    /// résout les noms de table sans distinction de casse à la création
    /// (vérifié : même un `ALTER TABLE ... RENAME TO` vers une casse
    /// différente échoue de la même façon — SQLite refuse la collision quel
    /// que soit le moyen employé pour la créer).
    /// </summary>
    [Fact]
    public void Une_table_existante_sous_une_casse_differente_n_est_pas_recreee_et_ne_leve_pas()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, """
                CREATE TABLE "Etablissement" ("etablissement_id" TEXT NOT NULL PRIMARY KEY, "nom" TEXT NOT NULL);
                INSERT INTO "Etablissement" VALUES ('44444444-4444-4444-4444-444444444444','École existante');
                """);
            ExecuterBrut(chemin, "PRAGMA user_version = 5");

            var ex = Record.Exception(() => AppliquerSurFichier(chemin));

            Assert.Null(ex);
            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Etablissement'"));
            Assert.Equal(0, Scalaire<int>(chemin, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'etablissement'"));
            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM \"Etablissement\""));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Simule une base locale créée avant que SessionExamen et CandidatExamen ne
    /// rejoignent le registre de synchronisation (Tâche 8, relation maître-détail) :
    /// EnsureCreated() sur une base neuve crée déjà les deux tables (le modèle
    /// courant les connaît), donc pour représenter l'ancien état on les supprime
    /// après coup puis on recule PRAGMA user_version à 6 (juste avant l'étape 7)
    /// pour forcer sa ré-application — version littérale, pas DerniereVersion - 1 :
    /// l'étape 7 reste la 7e quel que soit le nombre d'étapes ajoutées depuis.
    /// </summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_les_tables_session_examen_et_candidat_examen_les_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS candidat_examen", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS session_examen", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 6", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "session_examen", "etablissement_id"));
            Assert.Equal(1, CompterColonne(chemin, "session_examen", "est_supprime"));
            Assert.Equal(1, CompterColonne(chemin, "session_examen", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "candidat_examen", "session_examen_id"));
            Assert.Equal(1, CompterColonne(chemin, "candidat_examen", "est_supprime"));
            Assert.Equal(1, CompterColonne(chemin, "candidat_examen", "horodatages_champs"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    private const string TablesEleveEtStatutElevaAnciennes = """
        CREATE TABLE "statut_eleve" (
            "statut_eleve_id" TEXT NOT NULL PRIMARY KEY,
            "code" TEXT NOT NULL,
            "libelle" TEXT NOT NULL,
            "systeme" INTEGER NOT NULL,
            "etablissement_id" TEXT NULL
        );
        CREATE TABLE "eleve" (
            "eleve_id" TEXT NOT NULL PRIMARY KEY,
            "statut_eleve_id" TEXT NOT NULL
        );
        """;

    /// <summary>
    /// RAPPORT.md §39.8 : une base locale créée avant ce lot n'a ni les 3
    /// nouvelles colonnes d'Eleve, ni compte_comme_actif sur StatutEleve, ni
    /// l'index unique (etablissement_id, code) — EnsureCreated() ne modifie
    /// jamais un fichier existant. Sans l'étape 8, toute requête EF sur
    /// "statut_eleve" (qui projette systématiquement compte_comme_actif)
    /// échouait avec "no such column", laissant le menu Statut de l'écran
    /// "Nouvel élève" silencieusement vide (bug réel signalé après le push
    /// de ce lot).
    /// </summary>
    [Fact]
    public void Base_ancienne_recoit_les_colonnes_eleve_et_statut_eleve_et_lindex_unique()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TablesEleveEtStatutElevaAnciennes);
            ExecuterBrut(chemin, "PRAGMA user_version = 7");

            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "eleve", "lieu_naissance"));
            Assert.Equal(1, CompterColonne(chemin, "eleve", "etablissement_precedent"));
            Assert.Equal(1, CompterColonne(chemin, "eleve", "photo_nom_fichier"));
            Assert.Equal(1, CompterColonne(chemin, "statut_eleve", "compte_comme_actif"));
            Assert.Equal(1, Scalaire<int>(chemin,
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'IX_statut_eleve_etablissement_id_code'"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Bug latent trouvé le 2026-10-07 (audit dédié, second passage sur Finances) :
    /// mode_paiement/type_frais/periode_frais/echeancier/paiement/recu n'avaient jamais eu
    /// d'étape de rattrapage — créées exclusivement par le Up() d'InitialCreate, jamais rejoué
    /// par ce pont (MarquerInitialCreateCommeDejaAppliquee se contente de marquer InitialCreate
    /// "déjà appliquée" sans la rejouer). Resté invisible tant qu'aucune migration postérieure à
    /// InitialCreate ne touchait l'une de ces 6 tables ; AjoutReductionEcheancier (qui ajoute des
    /// colonnes à echeancier) l'a fait éclater avec "no such table: echeancier" sur une base
    /// réellement ancienne passée par GenieSoftLocalDbContext.MigrerOuCreer — voir
    /// GenieSoftLocalDbContextMigrationTests.Fichier_ancien_en_retard_est_rattrape_puis_adopte.
    /// Même patron que les étapes 3-7 ci-dessus : EnsureCreated() les crée déjà sur une base
    /// neuve (le modèle courant les connaît), donc on les supprime après coup puis on recule
    /// PRAGMA user_version à 8 (juste avant l'étape 9) pour forcer leur ré-application.
    ///
    /// echeancier ne doit PAS encore porter montant_reduction à ce stade (Appliquer seul,
    /// sans Database.Migrate() ensuite) : Etape9 recrée les 5 autres tables depuis le modèle
    /// courant (scriptCreation) mais retire délibérément montant_reduction/motif_reduction du
    /// CREATE TABLE "echeancier" via RetirerColonnesDeReduction, pour que la migration
    /// postérieure (AjoutReductionEcheancier) reste libre de les ajouter normalement —
    /// recréer directement la forme courante (colonnes incluses) ferait planter le Migrate()
    /// qui suit avec "duplicate column name: montant_reduction" (bug réellement rencontré en
    /// écrivant ce correctif). Couvert côté "les deux à la fois" par
    /// GenieSoftLocalDbContextMigrationTests.Fichier_ancien_en_retard_est_rattrape_puis_adopte,
    /// qui appelle MigrerOuCreer (Appliquer + Migrate) et vérifie montant_reduction présente.</summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_les_6_tables_de_finances_les_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            foreach (var table in new[] { "recu", "paiement", "echeancier", "periode_frais", "type_frais", "mode_paiement" })
                await contexte.Database.ExecuteSqlRawAsync($"DROP TABLE IF EXISTS {table}", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 8", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "mode_paiement", "libelle"));
            Assert.Equal(1, CompterColonne(chemin, "mode_paiement", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "type_frais", "nom"));
            Assert.Equal(1, CompterColonne(chemin, "type_frais", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "periode_frais", "libelle"));
            Assert.Equal(1, CompterColonne(chemin, "periode_frais", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "echeancier", "montant_total"));
            Assert.Equal(0, CompterColonne(chemin, "echeancier", "montant_reduction"));
            Assert.Equal(1, CompterColonne(chemin, "echeancier", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "paiement", "echeancier_id"));
            Assert.Equal(1, CompterColonne(chemin, "paiement", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "recu", "paiement_id"));
            Assert.Equal(1, CompterColonne(chemin, "recu", "horodatages_champs"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Même bug latent, trouvé en écrivant Etape10 (audit Documents puis RBAC, 2026-10-07) :
    /// "permission"/"role"/"role_permission" sont elles aussi créées exclusivement par InitialCreate
    /// (HasData), jamais par une étape de ce pont — plusieurs migrations postérieures leur ajoutaient
    /// déjà des lignes avant même celle-ci (dont AjoutRolesSystemeRbac, la première à toucher "role"
    /// lui-même). Même patron qu'Etape9 : EnsureCreated() les crée déjà sur une base neuve, donc on
    /// les supprime après coup puis on recule PRAGMA user_version à 9 (juste avant l'étape 10) pour
    /// forcer leur ré-application — vides (CreerTableSiAbsente ne rejoue jamais les INSERT de seed,
    /// voir sa doc), le prochain cycle de synchro les repeuplera.</summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_permission_ni_role_ni_role_permission_les_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            foreach (var table in new[] { "role_permission", "permission", "role" })
                await contexte.Database.ExecuteSqlRawAsync($"DROP TABLE IF EXISTS {table}", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 9", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "permission", "module"));
            Assert.Equal(1, CompterColonne(chemin, "permission", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "role", "code"));
            Assert.Equal(1, CompterColonne(chemin, "role", "horodatages_champs"));
            Assert.Equal(1, CompterColonne(chemin, "role_permission", "permission_id"));
            Assert.Equal(1, CompterColonne(chemin, "role_permission", "horodatages_champs"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Une base locale peut déjà porter, depuis avant ce correctif, deux
    /// statuts (etablissement_id, code) en double — exactement le défaut
    /// d'origine que l'index unique corrige (RAPPORT.md §39.2). La création
    /// de cet index échoue alors (contrainte violée dès la création) ; ce
    /// doit rester tolérable : les autres colonnes sont tout de même
    /// ajoutées et l'application démarre normalement plutôt que de planter
    /// à chaque ouverture.
    /// </summary>
    [Fact]
    public void Base_ancienne_avec_doublons_statut_eleve_ne_leve_pas_et_recoit_les_autres_colonnes()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TablesEleveEtStatutElevaAnciennes);
            ExecuterBrut(chemin, """
                INSERT INTO "statut_eleve" VALUES ('55555555-5555-5555-5555-555555555555','ACTIF','Actif',0,'66666666-6666-6666-6666-666666666666');
                INSERT INTO "statut_eleve" VALUES ('77777777-7777-7777-7777-777777777777','ACTIF','Actif (doublon)',0,'66666666-6666-6666-6666-666666666666');
                """);
            ExecuterBrut(chemin, "PRAGMA user_version = 7");

            var ex = Record.Exception(() => AppliquerSurFichier(chemin));

            Assert.Null(ex);
            Assert.Equal(1, CompterColonne(chemin, "statut_eleve", "compte_comme_actif"));
            Assert.Equal(2, Scalaire<int>(chemin, "SELECT COUNT(*) FROM statut_eleve"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    private const string TableClasseAncienneSansSalle = """
        CREATE TABLE "classe" (
            "classe_id" TEXT NOT NULL PRIMARY KEY,
            "etablissement_id" TEXT NOT NULL,
            "nom" TEXT NOT NULL
        );
        """;

    private const string TableStatutEnseignantAncienneAvecIndexSimple = """
        CREATE TABLE "statut_enseignant" (
            "statut_enseignant_id" TEXT NOT NULL PRIMARY KEY,
            "code" TEXT NOT NULL,
            "libelle" TEXT NOT NULL,
            "systeme" INTEGER NOT NULL,
            "etablissement_id" TEXT NULL
        );
        CREATE INDEX "IX_statut_enseignant_etablissement_id" ON "statut_enseignant" ("etablissement_id");
        """;

    /// <summary>
    /// Trouvé le 2026-10-12 ("creuse loin pour qu'on voit") : une base locale créée avant que
    /// Classe.Salle (2026-09-20) et l'index unique de StatutEnseignant (2026-10-04) n'existent
    /// dans le modèle n'a ni l'une ni l'autre — EnsureCreated() ne modifie jamais un fichier
    /// existant. Sans les étapes 11 et 12, toute requête EF sur "classe" (qui projette
    /// systématiquement Salle) échouait avec "no such column: c.salle", et un second statut
    /// enseignant avec le même (etablissement_id, code) était accepté sans erreur.
    /// </summary>
    [Fact]
    public void Base_ancienne_recoit_la_colonne_salle_et_lindex_unique_statut_enseignant()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableClasseAncienneSansSalle);
            ExecuterBrut(chemin, TableStatutEnseignantAncienneAvecIndexSimple);
            ExecuterBrut(chemin, "PRAGMA user_version = 10");

            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "classe", "salle"));
            Assert.Equal(0, Scalaire<int>(chemin,
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'IX_statut_enseignant_etablissement_id'"));
            Assert.Equal(1, Scalaire<int>(chemin,
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'IX_statut_enseignant_etablissement_id_code'"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Même raisonnement de tolérance qu'Etape8 (Base_ancienne_avec_doublons_statut_eleve...) :
    /// une base locale peut déjà porter, depuis avant ce correctif, deux statuts enseignants
    /// (etablissement_id, code) en double. La création de l'index unique échoue alors (contrainte
    /// violée dès la création) ; ce doit rester tolérable — la colonne salle de classe est tout de
    /// même ajoutée et l'application démarre normalement plutôt que de planter à chaque ouverture.
    /// </summary>
    [Fact]
    public void Base_ancienne_avec_doublons_statut_enseignant_ne_leve_pas_et_recoit_la_colonne_salle()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableClasseAncienneSansSalle);
            ExecuterBrut(chemin, TableStatutEnseignantAncienneAvecIndexSimple);
            ExecuterBrut(chemin, """
                INSERT INTO "statut_enseignant" VALUES ('88888888-8888-8888-8888-888888888888','PERMANENT','Permanent',0,'99999999-9999-9999-9999-999999999999');
                INSERT INTO "statut_enseignant" VALUES ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa','PERMANENT','Permanent (doublon)',0,'99999999-9999-9999-9999-999999999999');
                """);
            ExecuterBrut(chemin, "PRAGMA user_version = 10");

            var ex = Record.Exception(() => AppliquerSurFichier(chemin));

            Assert.Null(ex);
            Assert.Equal(1, CompterColonne(chemin, "classe", "salle"));
            Assert.Equal(2, Scalaire<int>(chemin, "SELECT COUNT(*) FROM statut_enseignant"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    private const string TableEnseignantAncienneSansEmail = """
        CREATE TABLE "enseignant" (
            "enseignant_id" TEXT NOT NULL PRIMARY KEY,
            "etablissement_id" TEXT NOT NULL,
            "nom" TEXT NOT NULL
        );
        """;

    /// <summary>
    /// Trouvé le 2026-10-12 en balayant les migrations serveur antérieures à l'InitialCreate du
    /// client (même sweep qu'Etape11/12) : une base locale créée avant que Enseignant.Email et la
    /// table EnseignantMatiere (2026-10-04) n'existent dans le modèle n'a ni l'une ni l'autre.
    /// </summary>
    [Fact]
    public void Base_ancienne_recoit_la_colonne_email_sur_enseignant_et_la_table_enseignant_matiere()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerBaseAncienne(chemin);
            ExecuterBrut(chemin, TableEnseignantAncienneSansEmail);
            ExecuterBrut(chemin, "PRAGMA user_version = 12");

            AppliquerSurFichier(chemin);

            Assert.Equal(1, CompterColonne(chemin, "enseignant", "email"));
            Assert.Equal(1, Scalaire<int>(chemin,
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'enseignant_matiere' COLLATE NOCASE"));
            Assert.Equal(1, CompterColonne(chemin, "enseignant_matiere", "etablissement_id"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>
    /// Simule une base locale créée avant qu'EnseignantMatiere ne rejoigne le client (table
    /// absente plutôt que simplement en retard) — même patron que les étapes 3-7/9/10 :
    /// EnsureCreated() sur une base neuve crée déjà la table (le modèle courant la connaît), donc
    /// pour représenter l'ancien état on la supprime après coup puis on recule PRAGMA user_version
    /// à 13 (juste avant l'étape 14) pour forcer sa ré-application.
    /// </summary>
    [Fact]
    public async Task Une_base_locale_existante_sans_la_table_enseignant_matiere_la_recoit_apres_Appliquer()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            contexte.Database.EnsureCreated();
            MigrationsLocales.Appliquer(contexte);

            await contexte.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS enseignant_matiere", TestContext.Current.CancellationToken);
            await contexte.Database.ExecuteSqlRawAsync("PRAGMA user_version = 13", TestContext.Current.CancellationToken);

            MigrationsLocales.Appliquer(contexte);

            Assert.Equal(1, CompterColonne(chemin, "enseignant_matiere", "etablissement_id"));
            Assert.Equal(1, CompterColonne(chemin, "enseignant_matiere", "horodatages_champs"));
            Assert.Equal(MigrationsLocales.DerniereVersion, Scalaire<int>(chemin, "PRAGMA user_version"));
        }
        finally { Nettoyer(chemin); }
    }
}
