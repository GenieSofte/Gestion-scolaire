using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationStructureScolaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_filiere",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "type_filiere",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "type_filiere",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "type_filiere",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "statut_enseignant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "statut_enseignant",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "statut_enseignant",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "statut_enseignant",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "statut_eleve",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "statut_eleve",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "statut_eleve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "statut_eleve",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "niveau_classe",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "niveau_classe",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "niveau_classe",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "niveau_classe",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "matiere",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "matiere",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "matiere",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "matiere",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "filiere",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "filiere",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "filiere",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "filiere",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "etablissement_cycle_actif",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "etablissement_cycle_actif",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "etablissement_cycle_actif",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "etablissement_cycle_actif",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "enseignant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "enseignant",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "enseignant",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "enseignant",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "classe",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "classe",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "classe",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "classe",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "annee_scolaire",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "annee_scolaire",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "annee_scolaire",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "annee_scolaire",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "affectation_enseignant",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "affectation_enseignant",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "affectation_enseignant",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "affectation_enseignant",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_filiere");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "type_filiere");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "type_filiere");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "type_filiere");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "statut_enseignant");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "statut_enseignant");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "statut_enseignant");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "statut_enseignant");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "statut_eleve");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "statut_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "statut_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "statut_eleve");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "niveau_classe");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "niveau_classe");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "niveau_classe");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "niveau_classe");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "filiere");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "filiere");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "filiere");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "filiere");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "etablissement_cycle_actif");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "etablissement_cycle_actif");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "etablissement_cycle_actif");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "etablissement_cycle_actif");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "enseignant");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "enseignant");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "enseignant");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "enseignant");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "classe");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "classe");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "classe");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "classe");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "annee_scolaire");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "annee_scolaire");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "annee_scolaire");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "annee_scolaire");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "affectation_enseignant");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "affectation_enseignant");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "affectation_enseignant");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "affectation_enseignant");
        }
    }
}
