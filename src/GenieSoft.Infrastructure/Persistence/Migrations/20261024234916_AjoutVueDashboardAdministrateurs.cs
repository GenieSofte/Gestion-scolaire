using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutVueDashboardAdministrateurs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Récupération assistée (mot de passe oublié, lot 4) : le dashboard de contrôle doit lister les
            // administrateurs d'un établissement pour en choisir un. Même principe que dashboard_nombre_eleves :
            // dashboard_lecture n'obtient AUCUN droit sur la table utilisateur, seulement cette vue — sans hash,
            // tampon de sécurité, téléphone ni courriel, et limitée aux comptes portant le rôle système ADMINISTRATEUR.
            migrationBuilder.Sql(
                """
                CREATE VIEW dashboard_administrateurs AS
                SELECT u.utilisateur_id, u.etablissement_id, u.nom_utilisateur, u.nom_complet, u.actif,
                       u.derniere_connexion, u.reinitialise_par_support_le
                FROM utilisateur u
                WHERE NOT u.est_supprime
                  AND EXISTS (
                      SELECT 1
                      FROM utilisateur_role ur
                      JOIN role r ON r.role_id = ur.role_id
                      WHERE ur.utilisateur_id = u.utilisateur_id
                        AND NOT ur.est_supprime
                        AND NOT r.est_supprime
                        AND r.systeme
                        AND r.code = 'ADMINISTRATEUR');
                """);

            migrationBuilder.Sql("GRANT SELECT ON dashboard_administrateurs TO dashboard_lecture;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dashboard_administrateurs;");
        }
    }
}
