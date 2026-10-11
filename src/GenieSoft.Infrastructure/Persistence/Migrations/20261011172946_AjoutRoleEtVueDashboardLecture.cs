using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRoleEtVueDashboardLecture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // RAPPORT.md / docs/superpowers/specs/2026-10-11-dashboard-controle-design.md :
            // rôle dédié, lecture seule, pour le dashboard de contrôle séparé — jamais de
            // droit sur une table métier (eleve, paiement, utilisateur...) directement,
            // seulement les 3 tables de métadonnées de synchro + une vue agrégée pour le
            // comptage d'élèves (jamais la table eleve elle-même).
            //
            // ATTENTION : mot de passe PLACEHOLDER ci-dessous — DOIT être changé
            // immédiatement après déploiement en production via :
            //   ALTER ROLE dashboard_lecture WITH PASSWORD '<secret réel, jamais commité>';
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'dashboard_lecture') THEN
                        CREATE ROLE dashboard_lecture WITH LOGIN PASSWORD 'a-changer-immediatement-en-production';
                    END IF;
                END $$;
                """);

            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    EXECUTE format('GRANT CONNECT ON DATABASE %I TO dashboard_lecture', current_database());
                END $$;
                """);

            migrationBuilder.Sql("GRANT USAGE ON SCHEMA public TO dashboard_lecture;");
            migrationBuilder.Sql("GRANT SELECT ON etablissement, appareil, journal_synchronisation TO dashboard_lecture;");

            migrationBuilder.Sql(
                """
                CREATE VIEW dashboard_nombre_eleves AS
                SELECT etablissement_id,
                       COUNT(*) FILTER (WHERE actif) AS nombre_actifs,
                       COUNT(*)                       AS nombre_total
                FROM eleve
                GROUP BY etablissement_id;
                """);

            migrationBuilder.Sql("GRANT SELECT ON dashboard_nombre_eleves TO dashboard_lecture;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dashboard_nombre_eleves;");
            migrationBuilder.Sql("REVOKE ALL ON etablissement, appareil, journal_synchronisation FROM dashboard_lecture;");

            // DROP ROLE échoue tant que le rôle détient encore des privilèges sur la base
            // (CONNECT) ou le schéma (USAGE) — révoqués ici avant la suppression du rôle.
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    EXECUTE format('REVOKE CONNECT ON DATABASE %I FROM dashboard_lecture', current_database());
                END $$;
                """);
            migrationBuilder.Sql("REVOKE USAGE ON SCHEMA public FROM dashboard_lecture;");

            migrationBuilder.Sql("DROP ROLE IF EXISTS dashboard_lecture;");
        }
    }
}
