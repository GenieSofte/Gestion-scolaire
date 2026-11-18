using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdministrateurPrincipal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_administrateur_principal",
                table: "utilisateur",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Écoles existantes (RAPPORT.md §154) : le compte administrateur actif le plus ancien devient l'administrateur principal.
            // Une école sans aucun administrateur actif n'en reçoit pas : le support GénieSoft en désigne un (réinitialisation support).
            migrationBuilder.Sql("""
                UPDATE utilisateur u SET est_administrateur_principal = TRUE
                WHERE u.utilisateur_id IN (
                    SELECT DISTINCT ON (c.etablissement_id) c.utilisateur_id
                    FROM utilisateur c
                    JOIN utilisateur_role ur ON ur.utilisateur_id = c.utilisateur_id
                    WHERE ur.role_id = '00000000-0000-0000-0002-000000000001' AND c.actif
                    ORDER BY c.etablissement_id, c.date_creation, c.utilisateur_id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_administrateur_principal",
                table: "utilisateur");
        }
    }
}
