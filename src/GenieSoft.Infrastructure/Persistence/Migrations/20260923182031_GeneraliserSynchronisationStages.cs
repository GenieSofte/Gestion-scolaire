using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationStages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "stage",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "stage",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "stage",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "stage");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "stage");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "stage");
        }
    }
}
