using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class IndexChangementsEnAttenteParAuteur : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_changement_sortant_EstEnvoye_EnQuarantaine",
                table: "changement_sortant");

            migrationBuilder.CreateIndex(
                name: "IX_changement_sortant_EstEnvoye_EnQuarantaine_AuteurId",
                table: "changement_sortant",
                columns: new[] { "EstEnvoye", "EnQuarantaine", "AuteurId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_changement_sortant_EstEnvoye_EnQuarantaine_AuteurId",
                table: "changement_sortant");

            migrationBuilder.CreateIndex(
                name: "IX_changement_sortant_EstEnvoye_EnQuarantaine",
                table: "changement_sortant",
                columns: new[] { "EstEnvoye", "EnQuarantaine" });
        }
    }
}
