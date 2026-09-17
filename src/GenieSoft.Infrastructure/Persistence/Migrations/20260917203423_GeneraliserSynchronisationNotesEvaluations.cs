using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationNotesEvaluations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_evaluation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "type_evaluation",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "type_evaluation",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "type_evaluation",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "synthese_periode_eleve",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "synthese_periode_eleve",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "synthese_periode_eleve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "synthese_periode_eleve",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "periode_notation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "periode_notation",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "periode_notation",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "periode_notation",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "note",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "note",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "note",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "note",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "journal_audit_notes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "journal_audit_notes",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "journal_audit_notes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "journal_audit_notes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "evaluation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "evaluation",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "evaluation",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "evaluation",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "coefficient_matiere",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "coefficient_matiere",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "coefficient_matiere",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "coefficient_matiere",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "bareme_notation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "bareme_notation",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "bareme_notation",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "bareme_notation",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_evaluation");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "type_evaluation");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "type_evaluation");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "type_evaluation");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "synthese_periode_eleve");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "synthese_periode_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "synthese_periode_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "synthese_periode_eleve");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "periode_notation");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "periode_notation");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "periode_notation");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "periode_notation");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "note");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "note");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "note");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "note");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "journal_audit_notes");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "journal_audit_notes");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "journal_audit_notes");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "journal_audit_notes");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "coefficient_matiere");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "coefficient_matiere");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "coefficient_matiere");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "coefficient_matiere");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "bareme_notation");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "bareme_notation");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "bareme_notation");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "bareme_notation");
        }
    }
}
