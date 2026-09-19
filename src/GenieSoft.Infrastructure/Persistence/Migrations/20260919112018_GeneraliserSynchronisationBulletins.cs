using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationBulletins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "synthese_bulletin",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "synthese_bulletin",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "synthese_bulletin",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "synthese_bulletin",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "ligne_bulletin",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "ligne_bulletin",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "ligne_bulletin",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "ligne_bulletin",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "gabarit_bulletin",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "gabarit_bulletin",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "gabarit_bulletin",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "gabarit_bulletin",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "bulletin",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "bulletin",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "bulletin",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "bulletin",
                type: "uuid",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000001"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "synthese_bulletin");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "synthese_bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "synthese_bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "synthese_bulletin");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "ligne_bulletin");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "ligne_bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "ligne_bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "ligne_bulletin");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "bulletin");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "bulletin");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "bulletin");
        }
    }
}
