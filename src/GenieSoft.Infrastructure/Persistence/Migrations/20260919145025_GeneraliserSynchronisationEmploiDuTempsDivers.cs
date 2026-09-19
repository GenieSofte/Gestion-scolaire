using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationEmploiDuTempsDivers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "journal_synchronisation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "journal_synchronisation",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "journal_synchronisation",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "journal_synchronisation",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "journal_conflit",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "journal_conflit",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "journal_conflit",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "journal_conflit",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "journal_audit",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "journal_audit",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "journal_audit",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "journal_audit",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "document_genere",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "document_genere",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "document_genere",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "document_genere",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "creneau_edt",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "creneau_edt",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "creneau_edt",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "creneau_edt",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "appareil",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "appareil",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "appareil",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "appareil",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "journal_synchronisation");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "journal_synchronisation");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "journal_synchronisation");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "journal_synchronisation");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "journal_conflit");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "journal_conflit");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "journal_conflit");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "journal_conflit");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "journal_audit");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "journal_audit");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "journal_audit");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "journal_audit");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "document_genere");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "document_genere");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "document_genere");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "document_genere");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "creneau_edt");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "creneau_edt");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "creneau_edt");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "creneau_edt");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "appareil");
        }
    }
}
