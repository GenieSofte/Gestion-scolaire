using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationFinances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_frais",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "type_frais",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "type_frais",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "type_frais",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "synthese_financiere_eleve",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "synthese_financiere_eleve",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "synthese_financiere_eleve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "synthese_financiere_eleve",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "recu",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "recu",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "recu",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "recu",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "periode_frais",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "periode_frais",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "periode_frais",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "periode_frais",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "paiement",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "paiement",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "paiement",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "paiement",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "mode_paiement",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "mode_paiement",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "mode_paiement",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "mode_paiement",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "echeancier",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "echeancier",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "echeancier",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "echeancier",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_frais");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "type_frais");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "type_frais");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "type_frais");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "synthese_financiere_eleve");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "synthese_financiere_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "synthese_financiere_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "synthese_financiere_eleve");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "recu");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "recu");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "recu");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "recu");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "periode_frais");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "periode_frais");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "periode_frais");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "periode_frais");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "paiement");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "paiement");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "paiement");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "paiement");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "mode_paiement");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "mode_paiement");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "mode_paiement");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "mode_paiement");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "echeancier");
        }
    }
}
