using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationExamens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "session_examen",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "session_examen",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "session_examen",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "session_examen",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "candidat_examen",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "candidat_examen",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "candidat_examen",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "candidat_examen",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "session_examen");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "session_examen");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "session_examen");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "session_examen");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "candidat_examen");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "candidat_examen");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "candidat_examen");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "candidat_examen");
        }
    }
}
