using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InformationsEnseignant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "annees_experience",
                table: "enseignant",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "numero_carte_identite",
                table: "enseignant",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "annees_experience",
                table: "enseignant");

            migrationBuilder.DropColumn(
                name: "numero_carte_identite",
                table: "enseignant");
        }
    }
}
