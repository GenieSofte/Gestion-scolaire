using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Évolution du schéma de la base SQLite locale, versionnée par
/// PRAGMA user_version. EnsureCreated ne modifie jamais un fichier existant :
/// ces étapes rattrapent les bases créées par une version antérieure.
/// Une base neuve et une base ancienne valent toutes deux user_version = 0,
/// donc chaque étape est idempotente (elle teste l'existant avant d'agir).
/// </summary>
public static class MigrationsLocales
{
    /// <summary>Étapes ordonnées ; ajouter la suivante ici sans toucher au mécanisme.
    /// Le 2e paramètre (scriptCreation) est le résultat de
    /// contexte.Database.GenerateCreateScript() sur le modèle courant, calculé
    /// une seule fois par Appliquer et transmis à toutes les étapes — Etape1 et
    /// Etape2 l'ignorent, les étapes qui créent une table absente (ex. Etape3)
    /// s'en servent via CreerTableSiAbsente.</summary>
    private static readonly IReadOnlyList<(int Version, Action<DbConnection, string> Etape)> Etapes = new (int, Action<DbConnection, string>)[]
    {
        (1, Etape1),
        (2, Etape2),
        (3, Etape3),
        (4, Etape4),
        (5, Etape5),
        (6, Etape6),
        (7, Etape7),
        (8, Etape8),
    };

    public static int DerniereVersion => Etapes[^1].Version;

    public static void Appliquer(GenieSoftLocalDbContext contexte)
    {
        var connexion = contexte.Database.GetDbConnection();
        var ouverteIci = connexion.State != System.Data.ConnectionState.Open;
        if (ouverteIci)
        {
            connexion.Open();
        }

        try
        {
            // Pré-contrôle hors verrou : OuvrirBaseParDefaut est appelé à
            // chaque action de l'interface et à chaque cycle de synchro, alors
            // que le schéma est déjà à jour dans l'immense majorité des cas.
            // Une simple lecture de PRAGMA user_version (aucun verrou
            // d'écriture) évite alors de disputer le verrou RESERVED à la
            // boucle de synchro. Ce n'est qu'un raccourci : dès qu'une étape
            // peut rester à appliquer, on repasse par le verrou ci-dessous et
            // par la relecture de la version DANS le verrou, qui reste seule
            // garante qu'une étape n'est jamais appliquée deux fois.
            if (Convert.ToInt32(Scalaire(connexion, "PRAGMA user_version")) >= DerniereVersion)
            {
                return;
            }

            // Lecture pure du modèle courant (pas besoin de la connexion ouverte
            // ci-dessus) : coûteux à générer, calculé une seule fois même si
            // plusieurs étapes en ont besoin.
            var scriptCreation = contexte.Database.GenerateCreateScript();

            // Verrou d'écriture AVANT de lire la version : l'interface et la
            // boucle de synchro peuvent ouvrir la base en même temps ; le
            // second attend puis relit une version déjà à jour.
            Executer(connexion, "BEGIN IMMEDIATE");
            try
            {
                var versionActuelle = Convert.ToInt32(Scalaire(connexion, "PRAGMA user_version"));
                foreach (var (version, etape) in Etapes)
                {
                    if (version <= versionActuelle)
                    {
                        continue;
                    }

                    etape(connexion, scriptCreation);
                    // PRAGMA n'accepte pas de paramètre ; la version est un entier interne.
                    Executer(connexion, $"PRAGMA user_version = {version}");
                }

                Executer(connexion, "COMMIT");
            }
            catch
            {
                try
                {
                    Executer(connexion, "ROLLBACK");
                }
                catch (DbException)
                {
                    // La transaction a pu être déjà terminée ; on relève l'erreur d'origine.
                }

                throw;
            }
        }
        finally
        {
            if (ouverteIci)
            {
                connexion.Close();
            }
        }
    }

    private static void Etape1(DbConnection cx, string scriptCreation)
    {
        AjouterColonneSiAbsente(cx, "changement_sortant", "NbTentatives", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsente(cx, "changement_sortant", "DerniereErreur", "TEXT NULL");
        AjouterColonneSiAbsente(cx, "changement_sortant", "EnQuarantaine", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsente(cx, "changement_sortant", "DateQuarantaine", "TEXT NULL");
        Executer(cx, "CREATE TABLE IF NOT EXISTS \"parametre_local\" (\"Cle\" TEXT NOT NULL CONSTRAINT \"PK_parametre_local\" PRIMARY KEY, \"Valeur\" TEXT NOT NULL)");
        Executer(cx, "CREATE INDEX IF NOT EXISTS \"IX_changement_sortant_EstEnvoye_EnQuarantaine\" ON \"changement_sortant\" (\"EstEnvoye\", \"EnQuarantaine\")");
    }

    private static void Etape2(DbConnection cx, string scriptCreation)
    {
        // Une base sans table utilisateur (pas encore créée) sera complète à sa création.
        var tableExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'utilisateur'")) > 0;
        if (tableExiste)
        {
            AjouterColonneSiAbsente(cx, "utilisateur", "doit_changer_mot_de_passe", "INTEGER NOT NULL DEFAULT 0");
        }
    }

    /// <summary>Stage rejoint la synchronisation (Tâche 2) : une base locale créée
    /// avant cette étape n'a jamais eu de table stage (EnsureCreated() ne modifie
    /// jamais un fichier existant). CreerTableSiAbsente la crée alors depuis le
    /// script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape3(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "stage");
    }

    /// <summary>EtablissementTypeEnseignementActif rejoint la synchronisation
    /// (Tâche 5) : une base locale créée avant cette étape n'a jamais eu de
    /// table etablissement_type_enseignement_actif (EnsureCreated() ne modifie
    /// jamais un fichier existant). CreerTableSiAbsente la crée alors depuis le
    /// script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape4(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "etablissement_type_enseignement_actif");
    }

    /// <summary>GrilleTarifaire rejoint la synchronisation (Tâche 6) : une base locale
    /// créée avant cette étape n'a jamais eu de table grille_tarifaire (EnsureCreated()
    /// ne modifie jamais un fichier existant). CreerTableSiAbsente la crée alors depuis
    /// le script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape5(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "grille_tarifaire");
    }

    /// <summary>Etablissement rejoint la synchronisation (Tâche 7, cas particulier :
    /// l'entité EST l'établissement, une seule ligne). Une base locale créée avant
    /// cette étape n'a jamais eu de table etablissement (EnsureCreated() ne modifie
    /// jamais un fichier existant). CreerTableSiAbsente la crée alors depuis le
    /// script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape6(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "etablissement");
    }

    /// <summary>SessionExamen et CandidatExamen rejoignent la synchronisation
    /// (Tâche 8, relation maître-détail comme Paiement/Recu) : une base locale
    /// créée avant cette étape n'a jamais eu ces deux tables (EnsureCreated()
    /// ne modifie jamais un fichier existant). CreerTableSiAbsente les crée
    /// alors depuis le script généré par le modèle courant, colonnes de
    /// synchro incluses — une fois par table.</summary>
    private static void Etape7(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "session_examen");
        CreerTableSiAbsente(cx, scriptCreation, "candidat_examen");
    }

    /// <summary>RAPPORT.md §39 : Eleve gagne 3 colonnes (lieu de naissance,
    /// établissement précédent, photo) et StatutEleve gagne
    /// compte_comme_actif + un index unique (etablissement_id, code) qui
    /// remplace l'ancien index simple sur etablissement_id — une base locale
    /// créée avant cette étape n'a aucune des deux (EnsureCreated() ne
    /// modifie jamais un fichier existant). Sans ce rattrapage, toute requête
    /// EF sur "statut_eleve" (qui projette systématiquement
    /// compte_comme_actif) échoue avec "no such column" — exception qui ne
    /// remonte nulle part puisque ElevesNouveauViewModel appelle
    /// ChargerStatutsAsync() sans l'attendre (tâche jetée, "_ ="), d'où un
    /// menu Statut silencieusement vide plutôt qu'un plantage visible.</summary>
    private static void Etape8(DbConnection cx, string scriptCreation)
    {
        // Même garde qu'Etape2 : une base sans ces tables (pas encore créées,
        // ou représentant un état antérieur à leur introduction) sera
        // complète à sa création — AjouterColonneSiAbsente suppose la table
        // existante et échouerait sinon avec "no such table".
        var eleveExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'eleve' COLLATE NOCASE")) > 0;
        if (eleveExiste)
        {
            AjouterColonneSiAbsente(cx, "eleve", "lieu_naissance", "TEXT NULL");
            AjouterColonneSiAbsente(cx, "eleve", "etablissement_precedent", "TEXT NULL");
            AjouterColonneSiAbsente(cx, "eleve", "photo_nom_fichier", "TEXT NULL");
        }

        var statutEleveExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'statut_eleve' COLLATE NOCASE")) > 0;
        if (statutEleveExiste)
        {
            AjouterColonneSiAbsente(cx, "statut_eleve", "compte_comme_actif", "INTEGER NOT NULL DEFAULT 1");

            Executer(cx, "DROP INDEX IF EXISTS \"IX_statut_eleve_etablissement_id\"");
            try
            {
                Executer(cx, "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_statut_eleve_etablissement_id_code\" ON \"statut_eleve\" (\"etablissement_id\", \"code\")");
            }
            catch (DbException)
            {
                // Une base locale peut déjà porter, depuis avant ce correctif,
                // des doublons (etablissement_id, code) — exactement le défaut
                // d'origine que cet index corrige. L'unicité réelle est de toute
                // façon appliquée côté serveur (409 générique,
                // GestionnaireExceptionsGlobalMiddleware) : on ne bloque pas le
                // démarrage de l'application pour un doublon local préexistant.
            }
        }
    }

    /// <summary>Rejoue, pour UNE table donnée, les instructions DDL (CREATE
    /// TABLE et ses CREATE INDEX / CREATE UNIQUE INDEX) que
    /// contexte.Database.GenerateCreateScript() a produites pour le modèle
    /// courant en entier — réutilisable par toute étape future qui doit faire
    /// apparaître une table neuve sur une base locale déjà existante (aucun
    /// mécanisme de ce type n'existait avant la Tâche 2 ; EnsureCreated() ne
    /// crée du schéma que sur un fichier qui n'existe pas encore du tout).
    /// Format réel de GenerateCreateScript() pour SQLite, vérifié
    /// empiriquement (dump du script généré sur ce modèle) : chaque
    /// instruction DDL (CREATE TABLE, CREATE INDEX, CREATE UNIQUE INDEX) est
    /// séparée de la suivante par exactement deux lignes vides (trois "\n"
    /// consécutifs) ; les INSERT de données de seed, eux, ne sont séparés que
    /// par une seule ligne vide — sans conséquence ici puisque seules les
    /// instructions DDL nous intéressent.</summary>
    private static void CreerTableSiAbsente(DbConnection cx, string scriptCreation, string table)
    {
        // COLLATE NOCASE : SQLite résout les noms de table sans distinction de
        // casse à la création (CREATE TABLE) — une comparaison de chaîne
        // sensible à la casse ici manquerait une table existante sous une
        // casse différente (bug réel trouvé le 2026-09-28 : une table
        // "Etablissement" pré-existante, "etablissement" en minuscules
        // partout ailleurs) et tenterait de la recréer, que SQLite refuse
        // alors avec "already exists" — pour la mauvaise raison apparente.
        var tableExiste = Convert.ToInt64(Scalaire(cx,
            $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{table}' COLLATE NOCASE")) > 0;
        if (tableExiste)
        {
            return;
        }

        var script = scriptCreation.Replace("\r\n", "\n");
        var instructions = script.Split("\n\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var instruction in instructions)
        {
            var texte = instruction.Trim();
            var estCreateTablePourCetteTable =
                texte.StartsWith("CREATE TABLE \"" + table + "\" (", StringComparison.Ordinal);
            var estIndexPourCetteTable =
                texte.StartsWith("CREATE", StringComparison.Ordinal) &&
                !texte.StartsWith("CREATE TABLE", StringComparison.Ordinal) &&
                texte.Contains("ON \"" + table + "\" (", StringComparison.Ordinal);

            if (estCreateTablePourCetteTable || estIndexPourCetteTable)
            {
                Executer(cx, texte.TrimEnd(';'));
            }
        }
    }

    private static void AjouterColonneSiAbsente(DbConnection cx, string table, string colonne, string definition)
    {
        var existe = Convert.ToInt64(Scalaire(cx,
            $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{colonne}'")) > 0;
        if (!existe)
        {
            Executer(cx, $"ALTER TABLE \"{table}\" ADD COLUMN \"{colonne}\" {definition}");
        }
    }

    private static void Executer(DbConnection cx, string sql)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static object? Scalaire(DbConnection cx, string sql)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }
}
