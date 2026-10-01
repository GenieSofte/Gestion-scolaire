using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutChampsEleveEtStatutCompteCommeActif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_statut_eleve_etablissement_id",
                table: "statut_eleve");

            migrationBuilder.AddColumn<bool>(
                name: "compte_comme_actif",
                table: "statut_eleve",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "etablissement_precedent",
                table: "eleve",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lieu_naissance",
                table: "eleve",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "photo_nom_fichier",
                table: "eleve",
                type: "character varying(260)",
                maxLength: 260,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_statut_eleve_etablissement_id_code",
                table: "statut_eleve",
                columns: new[] { "etablissement_id", "code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_statut_eleve_etablissement_id_code",
                table: "statut_eleve");

            migrationBuilder.DropColumn(
                name: "compte_comme_actif",
                table: "statut_eleve");

            migrationBuilder.DropColumn(
                name: "etablissement_precedent",
                table: "eleve");

            migrationBuilder.DropColumn(
                name: "lieu_naissance",
                table: "eleve");

            migrationBuilder.DropColumn(
                name: "photo_nom_fichier",
                table: "eleve");

            migrationBuilder.CreateIndex(
                name: "IX_statut_eleve_etablissement_id",
                table: "statut_eleve",
                column: "etablissement_id");
        }
    }
}
