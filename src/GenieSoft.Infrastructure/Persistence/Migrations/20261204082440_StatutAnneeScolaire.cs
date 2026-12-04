using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StatutAnneeScolaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "statut",
                table: "annee_scolaire",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "EnCours");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "statut",
                table: "annee_scolaire");
        }
    }
}
