using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Infrastructure.Persistence;

/// <summary>Travail 10d : sécurité au niveau des lignes (RLS) PostgreSQL, deuxième verrou derrière le filtre EF (Travail 10c).
/// Chaque table qui porte etablissement_id n'expose que les lignes de l'école posée sur la connexion (réglage de session
/// <c>app.etablissement_id</c>), plus les lignes système (etablissement_id nul). Réglage vide = pas de restriction : tâches de fond,
/// portes anonymes, migrations. FORCE : s'applique aussi au propriétaire des tables. Un super-utilisateur PostgreSQL l'ignore
/// toujours : en production l'API doit se connecter avec un rôle ordinaire (voir RAPPORT §175).</summary>
public static class SecuriteNiveauLigne
{
    public const string NomReglage = "app.etablissement_id";

    /// <summary>Idempotent : (ré)active la RLS et (re)crée la politique sur TOUTES les tables actuelles qui ont etablissement_id.
    /// À rejouer (nouvelle migration) quand une table d'école est ajoutée — IsolementEcolesTests le vérifie.</summary>
    public const string ScriptActivation = """
        DO $$
        DECLARE t text;
        BEGIN
          FOR t IN
            SELECT c.table_name FROM information_schema.columns c
            JOIN information_schema.tables tb ON tb.table_schema = c.table_schema AND tb.table_name = c.table_name AND tb.table_type = 'BASE TABLE'
            WHERE c.table_schema = current_schema() AND c.column_name = 'etablissement_id'
          LOOP
            -- NULLIF : PostgreSQL n'évalue pas forcément un OR de gauche à droite ; ''::uuid planterait.
            EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY', t);
            EXECUTE format('ALTER TABLE %I FORCE ROW LEVEL SECURITY', t);
            EXECUTE format('DROP POLICY IF EXISTS isolement_ecole ON %I', t);
            EXECUTE format($p$CREATE POLICY isolement_ecole ON %I USING (
                coalesce(current_setting('app.etablissement_id', true), '') = ''
                OR etablissement_id IS NULL
                OR etablissement_id = NULLIF(current_setting('app.etablissement_id', true), '')::uuid)$p$, t);
          END LOOP;
        END $$;
        """;

    public const string ScriptDesactivation = """
        DO $$
        DECLARE t text;
        BEGIN
          FOR t IN SELECT tablename FROM pg_policies WHERE schemaname = current_schema() AND policyname = 'isolement_ecole'
          LOOP
            EXECUTE format('DROP POLICY IF EXISTS isolement_ecole ON %I', t);
            EXECUTE format('ALTER TABLE %I NO FORCE ROW LEVEL SECURITY', t);
            EXECUTE format('ALTER TABLE %I DISABLE ROW LEVEL SECURITY', t);
          END LOOP;
        END $$;
        """;
}

/// <summary>Pose l'école de la requête sur chaque connexion ouverte (et la remet à vide sinon) : une connexion reprise du pool ne garde
/// jamais l'école d'une requête précédente. Sans état : l'école vient du contexte qui ouvre la connexion.</summary>
public sealed class EcoleCouranteConnexionInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var commande = Commande(connection, eventData);
        commande.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var commande = Commande(connection, eventData);
        await commande.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DbCommand Commande(DbConnection connection, ConnectionEndEventData eventData)
    {
        var commande = connection.CreateCommand();
        commande.CommandText = $"SELECT set_config('{SecuriteNiveauLigne.NomReglage}', @ecole, false)";
        var parametre = commande.CreateParameter();
        parametre.ParameterName = "ecole";
        parametre.Value = (eventData.Context as GenieSoftDbContext)?.EcoleCourante?.ToString() ?? string.Empty;
        commande.Parameters.Add(parametre);
        return commande;
    }
}
