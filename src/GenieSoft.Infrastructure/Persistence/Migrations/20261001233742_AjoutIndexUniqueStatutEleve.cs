using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutIndexUniqueStatutEleve : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_statut_eleve_etablissement_id_code",
                table: "statut_eleve");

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

            migrationBuilder.CreateIndex(
                name: "IX_statut_eleve_etablissement_id_code",
                table: "statut_eleve",
                columns: new[] { "etablissement_id", "code" });
        }
    }
}
