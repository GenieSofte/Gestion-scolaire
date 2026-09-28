using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationGrilleTarifaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "grille_tarifaire",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "grille_tarifaire",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "grille_tarifaire",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "grille_tarifaire");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "grille_tarifaire");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "grille_tarifaire");
        }
    }
}
