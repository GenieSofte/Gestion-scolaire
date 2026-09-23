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
    /// <summary>Étapes ordonnées ; ajouter la suivante ici sans toucher au mécanisme.</summary>
    private static readonly IReadOnlyList<(int Version, Action<DbConnection> Etape)> Etapes = new (int, Action<DbConnection>)[]
    {
        (1, Etape1),
        (2, Etape2),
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

                    etape(connexion);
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

    private static void Etape1(DbConnection cx)
    {
        AjouterColonneSiAbsente(cx, "changement_sortant", "NbTentatives", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsente(cx, "changement_sortant", "DerniereErreur", "TEXT NULL");
        AjouterColonneSiAbsente(cx, "changement_sortant", "EnQuarantaine", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsente(cx, "changement_sortant", "DateQuarantaine", "TEXT NULL");
        Executer(cx, "CREATE TABLE IF NOT EXISTS \"parametre_local\" (\"Cle\" TEXT NOT NULL CONSTRAINT \"PK_parametre_local\" PRIMARY KEY, \"Valeur\" TEXT NOT NULL)");
        Executer(cx, "CREATE INDEX IF NOT EXISTS \"IX_changement_sortant_EstEnvoye_EnQuarantaine\" ON \"changement_sortant\" (\"EstEnvoye\", \"EnQuarantaine\")");
    }

    private static void Etape2(DbConnection cx)
    {
        // Une base sans table utilisateur (pas encore créée) sera complète à sa création.
        var tableExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'utilisateur'")) > 0;
        if (tableExiste)
        {
            AjouterColonneSiAbsente(cx, "utilisateur", "doit_changer_mot_de_passe", "INTEGER NOT NULL DEFAULT 0");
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
