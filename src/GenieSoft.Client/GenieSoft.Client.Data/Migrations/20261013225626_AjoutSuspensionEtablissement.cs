using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutSuspensionEtablissement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "date_suspension",
                table: "etablissement",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_suspendu",
                table: "etablissement",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "motif_suspension",
                table: "etablissement",
                type: "TEXT",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "date_suspension",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "est_suspendu",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "motif_suspension",
                table: "etablissement");
        }
    }
}
