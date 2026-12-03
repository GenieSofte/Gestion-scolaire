using GenieSoft.Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>
/// RAPPORT.md §39.11 : remplace EnsureCreated()+MigrationsLocales.Appliquer()
/// par de vraies migrations EF (Database.Migrate()), avec un pont pour les
/// bases déjà créées par l'ancien mécanisme — voir
/// GenieSoftLocalDbContext.MigrerOuCreer pour le détail des 3 cas couverts
/// ici.
/// </summary>
public class GenieSoftLocalDbContextMigrationTests
{
    private static string CheminTemporaire() =>
        Path.Combine(Path.GetTempPath(), $"geniesoft-migrate-{Guid.NewGuid()}.db");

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

    /// <summary>Pose EXACTEMENT le schéma d'InitialCreate (son Up(), rien de plus,
    /// rien de la table __EFMigrationsHistory) — contrairement à
    /// contexte.Database.EnsureCreated(), qui reflète le modèle COURANT (donc,
    /// depuis le 2026-10-05 §58, déjà matiere_id/historique_presence en plus).
    /// EnsureCreated() simule mal un vrai poste ancien : son .db a été bâti par
    /// l'application alors installée, jamais par des colonnes qui n'existaient
    /// pas encore au moment où elle tournait. Sans ce correctif, les 3 tests
    /// "base ancienne" ci-dessous plantaient avec "duplicate column name:
    /// matiere_id" dès l'ajout de la première migration après InitialCreate —
    /// la leur, pas une vraie régression produit (MigrerOuCreer ne construit
    /// jamais lui-même une base via EnsureCreated()).</summary>
    private static void CreerSchemaInitialCreate(string chemin)
    {
        using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationInitialeId = migrations.Migrations.Keys.Single(id => id.EndsWith("_InitialCreate", StringComparison.Ordinal));
        var migration = migrations.CreateMigration(migrations.Migrations[migrationInitialeId], contexte.Database.ProviderName!);
        var generateur = fournisseur.GetRequiredService<IMigrationsSqlGenerator>();
        var modeleFinalise = fournisseur.GetRequiredService<IModelRuntimeInitializer>().Initialize(migration.TargetModel);

        foreach (var commande in generateur.Generate(migration.UpOperations, modeleFinalise))
        {
            ExecuterBrut(chemin, commande.CommandText);
        }
    }

    private static T Scalaire<T>(string chemin, string sql)
    {
        using var cx = new SqliteConnection($"Data Source={chemin}");
        cx.Open();
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        return (T)Convert.ChangeType(cmd.ExecuteScalar()!, typeof(T));
    }

    private static int CompterColonne(string chemin, string table, string colonne) =>
        Scalaire<int>(chemin, $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{colonne}'");

    private static int CompterTable(string chemin, string table) =>
        Scalaire<int>(chemin, $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{table}' COLLATE NOCASE");

    [Fact]
    public void Fichier_neuf_est_cree_integralement_par_Migrate()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            GenieSoftLocalDbContext.MigrerOuCreer(contexte);

            Assert.Equal(1, CompterTable(chemin, "eleve"));
            Assert.Equal(1, CompterTable(chemin, "statut_eleve"));
            Assert.Equal(1, CompterColonne(chemin, "statut_eleve", "compte_comme_actif"));
            Assert.Equal(1, CompterColonne(chemin, "eleve", "lieu_naissance"));
            Assert.Equal(1, CompterColonne(chemin, "eleve", "adresse"));
            Assert.Equal(1, CompterColonne(chemin, "bulletin", "gabarit_bulletin_id"));
            // 3 = "Gabarit standard" (seedé depuis l'origine) + "Général (avec rang)" + "Professionnel (sans
            // rang)" (Point 2 de l'audit, lot 1).
            Assert.Equal(3, Scalaire<int>(chemin, "SELECT COUNT(*) FROM gabarit_bulletin"));
            // Le lot 2 du §114 renomme les deux gabarits du lot 1 d'après les modèles prêts à l'emploi.
            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM gabarit_bulletin WHERE nom LIKE 'Collège / lycée%' AND systeme = 1"));
            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM gabarit_bulletin WHERE nom LIKE 'Formation professionnelle%'"));
            Assert.Equal(1, CompterTable(chemin, "__EFMigrationsHistory"));
            // 22 = InitialCreate + AjoutCoursEtHistoriquePresence (§58) + AjoutTypeExamenAssocieNiveauClasse (§59)
            // + AjoutPermissionsArchiverTypeEtPeriodeFrais (§64) + AjoutPermissionArchiverModePaiement (§65)
            // + AjoutDepensesEtCategoriesDepense (§66) + AjoutReductionEcheancier (§67)
            // + AjoutPermissionSupprimerDocumentGenere + AjoutRolesSystemeRbac (§69)
            // + AjoutNiveauClasseSurGrilleTarifaire (§74) + AjoutPermissionModifierEcheancier (§89)
            // + AjoutLicenceAppareil (licence par appareil) + AjoutEmpreinteSecondaireAppareil (empreinte secondaire, C4)
            // + AjoutSuspensionEtablissement (suspension d'établissement) + AjoutAdresseEleve (adresse élève)
            // + AjoutPermissionsSynchronisationRolesSysteme (socle synchro des rôles non-admin)
            // + AjoutPermissionArchiverCreneauEdt (Point 3.2, lot 3 : permission orpheline, jamais seedée)
            // + AjoutPermissionArchiverClasse (Point 7.5 de l'audit : mécanisme Archiver/Réactiver pour Classe)
            // + AjoutGabaritBulletinIdEtGabaritsSystemeBulletin (Point 2 de l'audit, lot 1 : rendu de bulletin
            // piloté par gabarit — colonne Bulletin.GabaritBulletinId + 2 gabarits système seedés)
            // + AjoutGabaritBulletinIdFk (FK + index sur cette colonne, dans une migration séparée —
            // voir BulletinConfiguration.cs et le commentaire de tête d'Etape16 pour la raison du découpage)
            // + AjoutModelesBulletinEtCategories (lot 2 du §114 : catégorie des types d'évaluation, nature/ordre des
            // matières, modèle par niveau, définition et version des modèles de bulletin)
            // + AjoutNeutralisationEtAnnulation (lot 5 du §114, RAPPORT.md §120 : note neutralisée, évaluation annulée)
            // + AjoutConseilDeClasse (lot 4 du §114, RAPPORT.md §121 : appréciations de matière, décisions du conseil)
            // + AjoutReferentielPaysEtMentionsOfficielles (RAPPORT.md §127.10 : copie du pays, mentions officielles)
            // — ce nombre suit le total de migrations existantes, à remonter à chaque nouvelle migration.
            Assert.Equal(48, Scalaire<int>(chemin, "SELECT COUNT(*) FROM __EFMigrationsHistory"));
            Assert.Equal(1, CompterColonne(chemin, "etablissement", "intitule_etat"));
            Assert.Equal(1, CompterColonne(chemin, "etablissement", "regions_pays"));
            Assert.Equal(1, CompterColonne(chemin, "etablissement", "direction_regionale"));
            Assert.Equal(1, CompterColonne(chemin, "note", "neutralisee"));
            Assert.Equal(1, CompterColonne(chemin, "note", "motif_neutralisation"));
            Assert.Equal(1, CompterColonne(chemin, "evaluation", "annulee"));
            Assert.Equal(1, CompterTable(chemin, "appreciation_matiere"));
            Assert.Equal(1, CompterTable(chemin, "decision_conseil_classe"));
            Assert.Equal(1, CompterColonne(chemin, "evaluation", "motif_annulation"));
            Assert.Equal(1, CompterColonne(chemin, "type_evaluation", "categorie"));
            Assert.Equal(1, CompterColonne(chemin, "matiere", "ordre_bulletin"));
            Assert.Equal(1, CompterColonne(chemin, "matiere", "groupe_bulletin"));
            Assert.Equal(1, CompterColonne(chemin, "matiere", "nature"));
            Assert.Equal(1, CompterColonne(chemin, "niveau_classe", "modele_bulletin_id"));
            Assert.Equal(1, CompterColonne(chemin, "gabarit_bulletin", "definition"));
            Assert.Equal(3, Scalaire<int>(chemin, "SELECT COUNT(*) FROM gabarit_bulletin WHERE definition IS NOT NULL AND version = 1"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Périodes d'emploi du temps : une base qui a déjà des créneaux reçoit une période « Année entière » par (classe, année), à l'Id
    /// déterministe que le serveur calcule aussi, et ses créneaux y sont rattachés. Rejouer le SQL ne crée ni doublon ni changement.</summary>
    [Fact]
    public void Creneaux_existants_rattaches_a_une_periode_annee_entiere_deterministe()
    {
        var chemin = CheminTemporaire();
        try
        {
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.GetService<IMigrator>().Migrate("20261106160542_CoefficientConduite");
            }

            const string ecole = "11111111-1111-1111-1111-111111111111";
            const string classe = "AAAAAAAA-0000-0000-0000-000000000001";
            const string annee = "BBBBBBBB-0000-0000-0000-0000000000FF";
            ExecuterBrut(chemin, $"PRAGMA foreign_keys = OFF; INSERT INTO annee_scolaire (annee_scolaire_id, etablissement_id, libelle, date_debut, date_fin, date_creation) "
                + $"VALUES ('{annee}', '{ecole}', '2026-2027', '2026-10-01 00:00:00', '2027-06-30 00:00:00', '2026-01-01 00:00:00')");
            foreach (var (id, jour) in new[] { ("CCCCCCCC-0000-0000-0000-000000000001", 1), ("CCCCCCCC-0000-0000-0000-000000000002", 2) })
                ExecuterBrut(chemin, "PRAGMA foreign_keys = OFF; INSERT INTO creneau_edt (creneau_id, etablissement_id, classe_id, matiere_id, enseignant_id, "
                    + $"annee_scolaire_id, jour_semaine, heure_debut, heure_fin, date_creation) VALUES ('{id}', '{ecole}', '{classe}', '{Guid.NewGuid()}', "
                    + $"'{Guid.NewGuid()}', '{annee}', {jour}, '08:00:00', '09:00:00', '2026-01-01 00:00:00')");

            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                GenieSoftLocalDbContext.MigrerOuCreer(contexte);
                var attendu = PeriodeEdt.IdAnneeEntiere(Guid.Parse(classe), Guid.Parse(annee));
                var periode = Assert.Single(contexte.PeriodesEdt.ToList());
                Assert.Equal(attendu, periode.Id);
                Assert.Equal(PeriodeEdt.LibelleAnneeEntiere, periode.Libelle);
                Assert.Equal(new DateTime(2026, 10, 1), periode.DateDebut.Date);
                Assert.Equal(new DateTime(2027, 6, 30), periode.DateFin.Date);
                Assert.All(contexte.CreneauxEdt.ToList(), c => Assert.Equal(attendu, c.PeriodeEdtId));

                // Rejouable : le SQL de données relancé ne crée aucun doublon.
                var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
                var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
                var id = migrations.Migrations.Keys.Single(k => k.EndsWith("_PeriodesEmploiDuTemps", StringComparison.Ordinal));
                var migration = migrations.CreateMigration(migrations.Migrations[id], contexte.Database.ProviderName!);
                foreach (var sql in migration.UpOperations.OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                    ExecuterBrut(chemin, sql.Sql);
            }

            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM periode_edt"));
            Assert.Equal(0, Scalaire<int>(chemin, "SELECT COUNT(*) FROM creneau_edt WHERE periode_edt_id IS NULL"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Créneau pas encore envoyé : la période « Année entière » créée par la migration part au push (création, champs horodatés)
    /// avec le rattachement du créneau ; une seule fois.</summary>
    [Fact]
    public void Periode_creee_par_migration_pour_un_creneau_non_envoye_est_mise_en_file()
    {
        var chemin = CheminTemporaire();
        try
        {
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
                contexte.GetService<IMigrator>().Migrate("20261106160542_CoefficientConduite");

            const string ecole = "11111111-1111-1111-1111-111111111111";
            const string classe = "AAAAAAAA-0000-0000-0000-000000000001";
            const string annee = "BBBBBBBB-0000-0000-0000-0000000000FF";
            const string creneau = "CCCCCCCC-0000-0000-0000-000000000001";
            ExecuterBrut(chemin, $"PRAGMA foreign_keys = OFF; INSERT INTO annee_scolaire (annee_scolaire_id, etablissement_id, libelle, date_debut, date_fin, date_creation) "
                + $"VALUES ('{annee}', '{ecole}', '2026-2027', '2026-10-01 00:00:00', '2027-06-30 00:00:00', '2026-01-01 00:00:00')");
            ExecuterBrut(chemin, "PRAGMA foreign_keys = OFF; INSERT INTO creneau_edt (creneau_id, etablissement_id, classe_id, matiere_id, enseignant_id, "
                + $"annee_scolaire_id, jour_semaine, heure_debut, heure_fin, date_creation) VALUES ('{creneau}', '{ecole}', '{classe}', '{Guid.NewGuid()}', "
                + $"'{Guid.NewGuid()}', '{annee}', 1, '08:00:00', '09:00:00', '2026-01-01 00:00:00')");
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.ChangementsSortants.Add(new ChangementSortant("creneauedt", Guid.Parse(creneau), "Creation", "{}", "{}", DateTime.UtcNow));
                contexte.SaveChanges();
            }

            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                GenieSoftLocalDbContext.MigrerOuCreer(contexte); // échoue en silence ici : la base de test n'a ni école ni classe
                contexte.Database.OpenConnection();
                contexte.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF");
                GenieSoftLocalDbContext.EnfilerPeriodesCreeesParMigration(contexte);
                GenieSoftLocalDbContext.EnfilerPeriodesCreeesParMigration(contexte); // rejoué : rien de plus
                var periodeId = PeriodeEdt.IdAnneeEntiere(Guid.Parse(classe), Guid.Parse(annee));
                var ligne = Assert.Single(contexte.ChangementsSortants.Where(c => c.NomTable == "periodeedt").ToList());
                Assert.Equal((periodeId, "Creation"), (ligne.EnregistrementId, ligne.TypeOperation));
                Assert.Contains("DateDebut", ligne.HorodatagesChampsJson);
                var rattachement = Assert.Single(contexte.ChangementsSortants.Where(c => c.NomTable == "creneauedt" && c.TypeOperation == "Modification").ToList());
                Assert.Contains(periodeId.ToString(), rattachement.ChampsJson, StringComparison.OrdinalIgnoreCase);
            }
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>RAPPORT.md §153 : chaque échéancier existant reçoit l'année de l'inscription qui couvre sa date, à défaut l'année active, à défaut
    /// la plus récente ; rien n'est supprimé, le SQL rejoué ne change rien ; un échéancier pas encore envoyé met son année en file, une fois.</summary>
    [Fact]
    public void Echeanciers_existants_recoivent_leur_annee_scolaire()
    {
        var chemin = CheminTemporaire();
        try
        {
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
                contexte.GetService<IMigrator>().Migrate("20261114205625_PeriodesEmploiDuTemps");

            static string D(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            var aujourdHui = DateTime.UtcNow.Date;
            const string ecole = "11111111-1111-1111-1111-111111111111", ecole2 = "22222222-2222-2222-2222-222222222222";
            const string anneePassee = "BBBBBBBB-0000-0000-0000-000000000001", anneeActive = "BBBBBBBB-0000-0000-0000-000000000002";
            const string anneeEcole2 = "BBBBBBBB-0000-0000-0000-000000000003";
            const string eleveInscrit = "EEEEEEEE-0000-0000-0000-000000000001", eleveSansInscription = "EEEEEEEE-0000-0000-0000-000000000002";
            const string echAncien = "DDDDDDDD-0000-0000-0000-000000000001", echSansInscription = "DDDDDDDD-0000-0000-0000-000000000002";
            const string echEcole2 = "DDDDDDDD-0000-0000-0000-000000000003";
            var debutPassee = aujourdHui.AddDays(-400);
            void Annee(string id, string etab, DateTime debut, DateTime fin) => ExecuterBrut(chemin,
                "PRAGMA foreign_keys = OFF; INSERT INTO annee_scolaire (annee_scolaire_id, etablissement_id, libelle, date_debut, date_fin, date_creation) "
                + $"VALUES ('{id}', '{etab}', 'A', '{D(debut)}', '{D(fin)}', '2020-01-01 00:00:00')");
            Annee(anneePassee, ecole, debutPassee, debutPassee.AddDays(300));
            Annee(anneeActive, ecole, aujourdHui.AddDays(-60), aujourdHui.AddDays(200));
            Annee(anneeEcole2, ecole2, new DateTime(2020, 9, 1), new DateTime(2021, 6, 30)); // seule, passée : « la plus récente »
            ExecuterBrut(chemin, "PRAGMA foreign_keys = OFF; INSERT INTO inscription (inscription_id, etablissement_id, eleve_id, annee_scolaire_id, classe_id, "
                + $"type_inscription, statut_inscription, date_creation) VALUES ('{Guid.NewGuid()}', '{ecole}', '{eleveInscrit}', '{anneePassee}', '{Guid.NewGuid()}', "
                + "'Nouvelle', 'Definitive', '2020-01-01 00:00:00')");
            void Ech(string id, string etab, string eleve, DateTime creation) => ExecuterBrut(chemin,
                "PRAGMA foreign_keys = OFF; INSERT INTO echeancier (echeancier_id, etablissement_id, eleve_id, type_frais_id, periode_frais_id, montant_total, "
                + $"montant_paye, solde, statut, montant_reduction, date_creation) VALUES ('{id}', '{etab}', '{eleve}', '{Guid.NewGuid()}', '{Guid.NewGuid()}', "
                + $"1000, 0, 1000, 'Actif', 0, '{D(creation)}')");
            Ech(echAncien, ecole, eleveInscrit, debutPassee.AddDays(30));
            Ech(echSansInscription, ecole, eleveSansInscription, debutPassee.AddDays(30));
            Ech(echEcole2, ecole2, eleveSansInscription, aujourdHui);
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.ChangementsSortants.Add(new ChangementSortant("echeancier", Guid.Parse(echSansInscription), "Creation", "{}", "{}", DateTime.UtcNow));
                contexte.SaveChanges();
            }

            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.GetService<IMigrator>().Migrate();
                string? AnneeDe(string ech) => Scalaire<string?>(chemin, $"SELECT annee_scolaire_id FROM echeancier WHERE echeancier_id = '{ech}'");
                Assert.Equal(anneePassee, AnneeDe(echAncien));            // inscription qui couvre la date de création
                Assert.Equal(anneeActive, AnneeDe(echSansInscription));   // année active de l'école
                Assert.Equal(anneeEcole2, AnneeDe(echEcole2));            // la plus récente
                Assert.Equal(3, Scalaire<int>(chemin, "SELECT COUNT(*) FROM echeancier"));

                // Rejouable : le SQL de données relancé ne change rien.
                ExecuterBrut(chemin, $"UPDATE echeancier SET annee_scolaire_id = '{anneeEcole2}' WHERE echeancier_id = '{echAncien}'");
                var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
                var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
                var id = migrations.Migrations.Keys.Single(k => k.EndsWith("_EcheancierAnneeScolaire", StringComparison.Ordinal));
                var migration = migrations.CreateMigration(migrations.Migrations[id], contexte.Database.ProviderName!);
                foreach (var sql in migration.UpOperations.OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                    ExecuterBrut(chemin, sql.Sql);
                Assert.Equal(anneeEcole2, AnneeDe(echAncien));

                // L'échéancier pas encore envoyé met son année en file (Modification horodatée), une seule fois.
                contexte.Database.OpenConnection();
                contexte.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF");
                GenieSoftLocalDbContext.EnfilerAnneesEcheanciersMigrees(contexte);
                GenieSoftLocalDbContext.EnfilerAnneesEcheanciersMigrees(contexte);
                var ligne = Assert.Single(contexte.ChangementsSortants.Where(c => c.NomTable == "echeancier" && c.TypeOperation == "Modification").ToList());
                Assert.Equal(Guid.Parse(echSansInscription), ligne.EnregistrementId);
                Assert.Contains("AnneeScolaireId", ligne.HorodatagesChampsJson);
                Assert.Contains(anneeActive, ligne.ChampsJson, StringComparison.OrdinalIgnoreCase);
            }
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>RAPPORT.md §127.10 : un établissement déjà présent sur le poste avant la migration du référentiel des pays reçoit
    /// la fiche du Niger et des mentions officielles préremplies (direction régionale d'après sa région), sans rien perdre.</summary>
    [Fact]
    public void Etablissement_existant_recoit_la_fiche_du_pays_et_ses_mentions()
    {
        var chemin = CheminTemporaire();
        try
        {
            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                contexte.GetService<IMigrator>().Migrate("20261023004158_AjoutConseilDeClasse");
            }

            const string colonnes = "etablissement_id, pays_id, nom, secteur, region, actif, seuil_moyenne_passage, delai_justification_absence_jours, "
                + "capacite_max_classe, blocage_bulletin_si_impaye, generation_matricule_automatique, version, date_creation";
            // Comme le poste réel (GenieSoftLocalDbContext.CreerOptions : ForeignKeys = false) : la table Pays du poste est vide.
            ExecuterBrut(chemin, $"PRAGMA foreign_keys = OFF; INSERT INTO etablissement ({colonnes}) VALUES ('11111111-1111-1111-1111-111111111111', "
                + "'00000000-0000-0000-0001-000000000001', 'CS Babari', 'Prive', 'Tahoua', 1, 10, 5, 60, 1, 1, 1, '2026-01-01 00:00:00')");
            ExecuterBrut(chemin, $"PRAGMA foreign_keys = OFF; INSERT INTO etablissement ({colonnes}) VALUES ('22222222-2222-2222-2222-222222222222', "
                + "'00000000-0000-0000-0001-000000000001', 'École sans région', 'Public', NULL, 1, 10, 5, 60, 1, 1, 1, '2026-01-01 00:00:00')");

            using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                GenieSoftLocalDbContext.MigrerOuCreer(contexte);
            }

            const string avecRegion = "FROM etablissement WHERE etablissement_id = '11111111-1111-1111-1111-111111111111'";
            Assert.Equal("CS Babari", Scalaire<string>(chemin, $"SELECT nom {avecRegion}"));
            Assert.Equal("Niger", Scalaire<string>(chemin, $"SELECT nom_pays {avecRegion}"));
            Assert.Equal("République du Niger", Scalaire<string>(chemin, $"SELECT intitule_etat {avecRegion}"));
            Assert.Equal("Fraternité – Travail – Progrès", Scalaire<string>(chemin, $"SELECT devise_nationale {avecRegion}"));
            Assert.Equal("Ministère de l'Éducation Nationale", Scalaire<string>(chemin, $"SELECT ministere_general {avecRegion}"));
            Assert.Equal("D.R.E.S / Tahoua", Scalaire<string>(chemin, $"SELECT direction_regionale {avecRegion}"));
            Assert.Equal("#E05206;#FFFFFF;#0DB02B", Scalaire<string>(chemin, $"SELECT couleurs_drapeau {avecRegion}"));
            Assert.Equal(8, Pays.DecouperRegions(Scalaire<string>(chemin, $"SELECT regions_pays {avecRegion}")).Count);
            Assert.Equal("D.R.E.S", Scalaire<string>(chemin,
                "SELECT direction_regionale FROM etablissement WHERE etablissement_id = '22222222-2222-2222-2222-222222222222'"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Simule une base créée avant ce chantier par
    /// EnsureCreated()+MigrationsLocales (déjà à l'Étape 8, cas le plus
    /// courant sur les postes existants) : aucune table d'historique EF,
    /// mais un schéma déjà strictement identique au modèle actuel.</summary>
    [Fact]
    public void Fichier_ancien_deja_a_jour_est_adopte_sans_rejouer_de_ddl()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerSchemaInitialCreate(chemin);
            using (var contexteCreation = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                MigrationsLocales.Appliquer(contexteCreation);
            }

            Assert.Equal(0, CompterTable(chemin, "__EFMigrationsHistory"));

            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            var ex = Record.Exception(() => GenieSoftLocalDbContext.MigrerOuCreer(contexte));

            Assert.Null(ex);
            Assert.Equal(1, CompterTable(chemin, "__EFMigrationsHistory"));
            Assert.Equal(48, Scalaire<int>(chemin, "SELECT COUNT(*) FROM __EFMigrationsHistory"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Base ancienne ET en retard (jamais rattrapée depuis sa
    /// création, PRAGMA user_version resté à 0 — ni les colonnes de
    /// quarantaine de l'Étape 1, ni compte_comme_actif de l'Étape 8) :
    /// MigrerOuCreer doit encore la rattraper via MigrationsLocales avant de
    /// poser le pont, pas supposer qu'elle est déjà à jour simplement parce
    /// qu'elle a des tables. "eleve"/"statut_eleve"/"niveau_classe" existent
    /// déjà dans leur forme la plus ancienne (comme sur un vrai poste : ces
    /// tables n'ont jamais manqué entièrement, seulement certaines colonnes
    /// récentes — "niveau_classe" sans type_examen_associe, §59, exactement
    /// comme "presence" sans matiere_id, §58, ajoutée au fixture pour la
    /// même raison : la migration réelle qui suit, pas MigrationsLocales,
    /// doit trouver la table pour pouvoir y ajouter sa colonne), contrairement
    /// à "stage" ou "etablissement" (rejointes bien plus tard, elles peuvent
    /// manquer entièrement sur une base très ancienne — hors périmètre de ce
    /// test, déjà couvert par MigrationsLocalesTests).</summary>
    [Fact]
    public void Fichier_ancien_en_retard_est_rattrape_puis_adopte()
    {
        var chemin = CheminTemporaire();
        try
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
                CREATE TABLE "presence" (
                    "presence_id" TEXT NOT NULL PRIMARY KEY,
                    "etablissement_id" TEXT NOT NULL,
                    "eleve_id" TEXT NOT NULL,
                    "classe_id" TEXT NOT NULL,
                    "date" TEXT NOT NULL,
                    "statut" TEXT NOT NULL,
                    "motif_absence_id" TEXT NULL,
                    "justification_statut" TEXT NULL,
                    "enregistre_par" TEXT NULL,
                    "date_creation" TEXT NOT NULL,
                    "date_modification" TEXT NULL,
                    "est_supprime" INTEGER NOT NULL,
                    "supprime_le" TEXT NULL,
                    "supprime_par_id" TEXT NULL,
                    "horodatages_champs" TEXT NOT NULL
                );
                CREATE TABLE "niveau_classe" (
                    "niveau_classe_id" TEXT NOT NULL PRIMARY KEY,
                    "etablissement_id" TEXT NOT NULL,
                    "nom" TEXT NOT NULL,
                    "cycle" TEXT NOT NULL
                );
                CREATE TABLE "permission" (
                    "permission_id" TEXT NOT NULL PRIMARY KEY,
                    "module" TEXT NOT NULL,
                    "action" TEXT NOT NULL,
                    "portee" TEXT NULL,
                    "date_creation" TEXT NOT NULL,
                    "date_modification" TEXT NULL,
                    "est_supprime" INTEGER NOT NULL DEFAULT 0,
                    "supprime_le" TEXT NULL,
                    "supprime_par_id" TEXT NULL,
                    "horodatages_champs" TEXT NOT NULL
                );
                CREATE TABLE "role_permission" (
                    "role_permission_id" TEXT NOT NULL PRIMARY KEY,
                    "role_id" TEXT NOT NULL,
                    "permission_id" TEXT NOT NULL,
                    "etablissement_id" TEXT NULL,
                    "date_creation" TEXT NOT NULL,
                    "date_modification" TEXT NULL,
                    "est_supprime" INTEGER NOT NULL DEFAULT 0,
                    "supprime_le" TEXT NULL,
                    "supprime_par_id" TEXT NULL,
                    "horodatages_champs" TEXT NOT NULL
                );
                CREATE TABLE "note" (
                    "note_id" TEXT NOT NULL PRIMARY KEY
                );
                CREATE TABLE "evaluation" (
                    "evaluation_id" TEXT NOT NULL PRIMARY KEY
                );
                CREATE TABLE "annee_scolaire" (
                    "annee_scolaire_id" TEXT NOT NULL PRIMARY KEY, "etablissement_id" TEXT NOT NULL, "date_debut" TEXT NOT NULL, "date_fin" TEXT NOT NULL
                );
                CREATE TABLE "creneau_edt" (
                    "creneau_id" TEXT NOT NULL PRIMARY KEY, "classe_id" TEXT NOT NULL, "annee_scolaire_id" TEXT NOT NULL, "etablissement_id" TEXT NOT NULL
                );
                """);

            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            var ex = Record.Exception(() => GenieSoftLocalDbContext.MigrerOuCreer(contexte));

            Assert.Null(ex);
            // §120 (lot 5) : "note" et "evaluation" existent sur tout fichier réel (InitialCreate) ; la migration y ajoute
            // la neutralisation et l'annulation. Elles figurent donc dans ce schéma d'ancien fichier (sinon "no such table: note").
            Assert.Equal(1, CompterColonne(chemin, "note", "neutralisee"));
            Assert.Equal(1, CompterColonne(chemin, "evaluation", "annulee"));
            // §121 (lot 4) : le conseil de classe crée ses deux tables, même sur un ancien fichier.
            Assert.Equal(1, CompterTable(chemin, "appreciation_matiere"));
            Assert.Equal(1, CompterTable(chemin, "decision_conseil_classe"));
            Assert.Equal(1, CompterColonne(chemin, "changement_sortant", "NbTentatives"));
            Assert.Equal(1, CompterColonne(chemin, "statut_eleve", "compte_comme_actif"));
            Assert.Equal(1, CompterColonne(chemin, "eleve", "lieu_naissance"));
            Assert.Equal(1, CompterColonne(chemin, "niveau_classe", "type_examen_associe"));
            // Etape16 (Point 2 de l'audit, lot 1) : "bulletin"/"gabarit_bulletin"/"ligne_bulletin"/
            // "synthese_bulletin" n'existaient pas du tout sur cette base — jamais créées que par
            // InitialCreate (HasData), jamais par ce pont, jusqu'à l'ajout de cette étape.
            Assert.Equal(1, CompterTable(chemin, "bulletin"));
            Assert.Equal(1, CompterTable(chemin, "gabarit_bulletin"));
            Assert.Equal(1, CompterTable(chemin, "ligne_bulletin"));
            Assert.Equal(1, CompterTable(chemin, "synthese_bulletin"));
            Assert.Equal(1, CompterColonne(chemin, "bulletin", "gabarit_bulletin_id"));
            // "classe"/"utilisateur"/"inscription"/"periode_notation" n'existaient pas non plus sur
            // cette base — nécessaires pour que le rebuild SQLite de "bulletin" (AjoutGabaritBulletinIdFk,
            // AddForeignKey) trouve bien ses 4 tables référencées par contrainte FOREIGN KEY ; voir le
            // commentaire de tête d'Etape16 pour le mécanisme exact ("no such table: main.utilisateur").
            Assert.Equal(1, CompterTable(chemin, "classe"));
            Assert.Equal(1, CompterTable(chemin, "utilisateur"));
            Assert.Equal(1, CompterTable(chemin, "inscription"));
            Assert.Equal(1, CompterTable(chemin, "periode_notation"));
            Assert.Equal(1, CompterTable(chemin, "__EFMigrationsHistory"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Corrige Important #2 (2e revue finale du 2026-10-13) : reproduit la fenêtre
    /// historique précise décrite par la revue — une base dont "etablissement" existe déjà
    /// (posée par un ancien Etape6, SANS max_appareils, exactement le schéma d'InitialCreate
    /// avant que AjoutLicenceAppareil n'introduise cette colonne) alors qu'"appareil" n'existe
    /// PAS ENCORE DU TOUT. Dans ce cas précis, Etape15 (CreerTableSiAbsente) crée "appareil"
    /// depuis le modèle COURANT — donc déjà avec les 4 colonnes de licence — tandis
    /// qu'Etape6 (CreerTableSiAbsente aussi) ne touche PAS à "etablissement" puisqu'elle
    /// existe déjà (CreerTableSiAbsente ne rajoute jamais de colonne à une table
    /// existante). L'ancien garde-fou (conditionné à la présence de max_appareils sur
    /// etablissement) renvoyait donc tôt sans rien patcher ni marquer AjoutLicenceAppareil
    /// appliquée : Migrate() tentait alors de la rejouer pour de vrai, et son AddColumn sur
    /// "appareil" plantait avec "duplicate column name" puisque la colonne existait déjà.
    /// Le correctif rend les deux garde-fous inconditionnels : ils patchent toujours ce qui
    /// manque (idempotent par colonne) puis marquent toujours leur migration appliquée.</summary>
    [Fact]
    public void Fichier_ancien_etablissement_sans_max_appareils_et_appareil_absent_est_rattrape_sans_planter()
    {
        var chemin = CheminTemporaire();
        try
        {
            // Pose le schéma EXACT du Up() littéral d'InitialCreate (donc "etablissement"
            // SANS max_appareils, colonne posée seulement par AjoutLicenceAppareil, une
            // migration postérieure) — même technique que
            // Fichier_ancien_deja_a_jour_est_adopte_sans_rejouer_de_ddl ci-dessus. InitialCreate
            // y crée aussi "appareil", mais dans sa forme D'ALORS (sans aucune des 8 colonnes
            // de licence, posées par AjoutLicenceAppareil/AjoutEmpreinteSecondaireAppareil,
            // elles aussi postérieures) : on la supprime ensuite pour simuler une base encore
            // plus ancienne où "appareil" n'existait pas du tout — c'est cette combinaison
            // précise (etablissement déjà là sans max_appareils + appareil totalement absente)
            // qu'Etape15 (CreerTableSiAbsente, modèle COURANT) recrée directement COMPLÈTE,
            // déclenchant le défaut décrit par la revue si le pont reste conditionnel.
            CreerSchemaInitialCreate(chemin);
            ExecuterBrut(chemin, "DROP TABLE \"appareil\";");

            Assert.Equal(0, CompterColonne(chemin, "etablissement", "max_appareils"));
            Assert.Equal(0, CompterTable(chemin, "appareil"));

            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            var ex = Record.Exception(() => GenieSoftLocalDbContext.MigrerOuCreer(contexte));

            Assert.Null(ex);
            Assert.Equal(1, CompterColonne(chemin, "etablissement", "max_appareils"));
            Assert.Equal(1, CompterTable(chemin, "appareil"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "empreinte_materielle"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "statut_licence"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "date_debut_attente"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "date_validation"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "empreinte_secondaire"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "statut_secondaire"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "date_debut_attente_secondaire"));
            Assert.Equal(1, CompterColonne(chemin, "appareil", "date_validation_secondaire"));
            Assert.Equal(1, CompterTable(chemin, "__EFMigrationsHistory"));
        }
        finally { Nettoyer(chemin); }
    }

    [Fact]
    public void Deux_appels_successifs_le_second_ne_fait_rien_de_plus()
    {
        var chemin = CheminTemporaire();
        try
        {
            using var contexte1 = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            GenieSoftLocalDbContext.MigrerOuCreer(contexte1);

            using var contexte2 = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            var ex = Record.Exception(() => GenieSoftLocalDbContext.MigrerOuCreer(contexte2));

            Assert.Null(ex);
            Assert.Equal(48, Scalaire<int>(chemin, "SELECT COUNT(*) FROM __EFMigrationsHistory"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>Reproduit le scénario réel documenté sur MigrerOuCreer :
    /// une trentaine de Service*Local appellent chacun
    /// OuvrirBaseParDefaut() au démarrage, donc MigrerOuCreer en même temps,
    /// sur une base ancienne jamais encore passée par le pont. Sans le
    /// verrou .NET (VerrouMigration), plusieurs threads pourraient tenter de
    /// créer "__EFMigrationsHistory" en même temps (CreateIfNotExists()
    /// n'est pas lui-même atomique) et planter.</summary>
    [Fact]
    public async Task Appels_concurrents_sur_base_ancienne_aboutissent_sans_exception()
    {
        for (var essai = 0; essai < 5; essai++)
        {
            var chemin = CheminTemporaire();
            try
            {
                CreerSchemaInitialCreate(chemin);
                using (var contexteCreation = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
                {
                    MigrationsLocales.Appliquer(contexteCreation);
                }

                using var depart = new ManualResetEventSlim(false);
                var contextes = Enumerable.Range(0, 8)
                    .Select(_ => new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
                    .ToList();
                try
                {
                    var taches = contextes.Select(c => Task.Run(() =>
                    {
                        depart.Wait();
                        GenieSoftLocalDbContext.MigrerOuCreer(c);
                    })).ToArray();
                    depart.Set();
                    await Task.WhenAll(taches);
                }
                finally
                {
                    foreach (var c in contextes) await c.DisposeAsync();
                }

                Assert.Equal(1, CompterTable(chemin, "__EFMigrationsHistory"));
                Assert.Equal(48, Scalaire<int>(chemin, "SELECT COUNT(*) FROM __EFMigrationsHistory"));
            }
            finally { Nettoyer(chemin); }
        }
    }

    /// <summary>Preuve de bout en bout qu'une base rattrapée par le pont se
    /// comporte ensuite comme un contexte EF ordinaire : écrire une entité
    /// réelle (pas seulement inspecter le schéma brut) réussit.</summary>
    [Fact]
    public async Task Fichier_ancien_adopte_reste_utilisable_pour_de_vraies_ecritures()
    {
        var chemin = CheminTemporaire();
        try
        {
            CreerSchemaInitialCreate(chemin);
            using (var contexteCreation = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
            {
                MigrationsLocales.Appliquer(contexteCreation);
            }

            using var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
            GenieSoftLocalDbContext.MigrerOuCreer(contexte);

            var etablissementId = Guid.NewGuid();
            contexte.StatutsEleves.Add(new StatutEleve("ACTIF-MIGR", "Actif", systeme: false, etablissementId));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(1, Scalaire<int>(chemin, "SELECT COUNT(*) FROM statut_eleve WHERE code = 'ACTIF-MIGR'"));
        }
        finally { Nettoyer(chemin); }
    }

    /// <summary>RAPPORT.md §81 : mesuré en conditions réelles, un appel à <see cref="GenieSoftLocalDbContext.MigrerOuCreer"/>
    /// coûte ~2,8 s sur la base chiffrée de production (1,1 s même sans chiffrement) alors
    /// qu'aucune migration n'est en attente après le premier appel. <see cref="GenieSoftLocalDbContext.OuvrirBaseParDefaut"/>
    /// le repayait pourtant à CHAQUE appel (138 sites, un par méthode de chacun des ~40
    /// Service*Local), sous un verrou process-wide qui annulait tout parallélisme (ex. Task.WhenAll
    /// d'un tableau de bord) — un écran chargeant 5 à 10 sources en parallèle prenait alors
    /// 15 à 30 s, perçu comme un plantage. Corrigé en mémorisant, par chemin de fichier, qu'une
    /// vérification a déjà eu lieu pour tout le processus. Appelle directement OuvrirBaseParDefaut
    /// (pas seulement MigrerOuCreer) : c'est elle qui porte le correctif, et c'est le seul moyen de
    /// l'exercer réellement — au prix de toucher le dossier de données réel de ce poste (même
    /// convention déjà suivie par ServiceFilieresLocalTests/ServiceGrillesTarifairesLocalTests côté
    /// Client.Tests). Seuil généreux (2 s) pour rester robuste à la lenteur occasionnelle d'une CI,
    /// très loin des ~1,1-2,8 s mesurés pour un appel qui, lui, revalide réellement.</summary>
    [Fact]
    public void OuvrirBaseParDefaut_un_second_appel_du_processus_ne_revalide_plus_les_migrations()
    {
        using (GenieSoftLocalDbContext.OuvrirBaseParDefaut()) { }

        var chrono = System.Diagnostics.Stopwatch.StartNew();
        using (GenieSoftLocalDbContext.OuvrirBaseParDefaut()) { }
        chrono.Stop();

        Assert.True(chrono.ElapsedMilliseconds < 2000,
            $"Un second appel à OuvrirBaseParDefaut() dans le même processus ne doit plus repayer la vérification de migration (mesuré : {chrono.ElapsedMilliseconds} ms).");
    }
}
