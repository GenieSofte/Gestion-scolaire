using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class OrganisationEmploiDuTemps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "emploi_du_temps_hebdomadaire",
                table: "etablissement",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "emploi_du_temps_hebdomadaire",
                table: "etablissement");
        }
    }
}
