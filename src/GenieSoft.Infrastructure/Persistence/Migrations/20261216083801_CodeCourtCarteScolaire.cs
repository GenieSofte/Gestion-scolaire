using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CodeCourtCarteScolaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_carte_scolaire_etablissement_id",
                table: "carte_scolaire");

            migrationBuilder.AddColumn<string>(
                name: "code_ecole_carte",
                table: "etablissement",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "carte_scolaire",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_etablissement_code_ecole_carte",
                table: "etablissement",
                column: "code_ecole_carte",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_etablissement_id_code",
                table: "carte_scolaire",
                columns: new[] { "etablissement_id", "code" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_etablissement_code_ecole_carte",
                table: "etablissement");

            migrationBuilder.DropIndex(
                name: "IX_carte_scolaire_etablissement_id_code",
                table: "carte_scolaire");

            migrationBuilder.DropColumn(
                name: "code_ecole_carte",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "code",
                table: "carte_scolaire");

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_etablissement_id",
                table: "carte_scolaire",
                column: "etablissement_id");
        }
    }
}
