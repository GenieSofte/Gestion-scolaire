using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <summary>AUDIT W9 : le rôle dashboard_lecture lisait toute la table etablissement, clé de contrôle des cartes comprise. Il garde
    /// toutes les colonnes sauf celle-là. Une colonne ajoutée plus tard n'est pas lisible tant qu'une migration ne l'accorde pas.</summary>
    [DbContext(typeof(GenieSoftDbContext))]
    [Migration("20261031120000_RestreindreLectureEtablissementDashboard")]
    public partial class RestreindreLectureEtablissementDashboard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                DECLARE colonnes text;
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'dashboard_lecture') THEN RETURN; END IF;
                    SELECT string_agg(quote_ident(column_name), ', ' ORDER BY ordinal_position) INTO colonnes
                    FROM information_schema.columns
                    WHERE table_schema = current_schema() AND table_name = 'etablissement' AND column_name <> 'cle_verification_carte';
                    REVOKE SELECT ON etablissement FROM dashboard_lecture;
                    EXECUTE format('GRANT SELECT (%s) ON etablissement TO dashboard_lecture', colonnes);
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'dashboard_lecture') THEN
                        GRANT SELECT ON etablissement TO dashboard_lecture;
                    END IF;
                END $$;
                """);
        }
    }
}
