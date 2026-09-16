using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationElevesVieScolaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_sanction",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "type_sanction",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "type_sanction",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "type_sanction",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_incident",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "type_incident",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "type_incident",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "type_incident",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_document",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "type_document",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "type_document",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "type_document",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "tuteur",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "tuteur",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "tuteur",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "tuteur",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "sanction",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "sanction",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "sanction",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "sanction",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "presence",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "presence",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "presence",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "presence",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "motif_absence",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "motif_absence",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "motif_absence",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "motif_absence",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "inscription",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "inscription",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "inscription",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "inscription",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "incident_disciplinaire",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "incident_disciplinaire",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "incident_disciplinaire",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "incident_disciplinaire",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "historique_statut_eleve",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "historique_statut_eleve",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "historique_statut_eleve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "historique_statut_eleve",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "historique_scolaire",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "historique_scolaire",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "historique_scolaire",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "historique_scolaire",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "eleve_tuteur",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "eleve_tuteur",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "eleve_tuteur",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "eleve_tuteur",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "document_eleve",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "document_eleve",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "document_eleve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "document_eleve",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "autorisation_sortie",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "autorisation_sortie",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "autorisation_sortie",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "autorisation_sortie",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "alerte_absence",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "alerte_absence",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "alerte_absence",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "alerte_absence",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_sanction");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "type_sanction");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "type_sanction");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "type_sanction");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_incident");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "type_incident");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "type_incident");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "type_incident");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_document");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "type_document");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "type_document");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "type_document");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "tuteur");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "tuteur");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "tuteur");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "tuteur");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "sanction");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "sanction");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "sanction");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "sanction");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "presence");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "presence");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "presence");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "presence");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "motif_absence");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "motif_absence");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "motif_absence");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "motif_absence");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "inscription");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "inscription");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "inscription");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "inscription");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "incident_disciplinaire");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "incident_disciplinaire");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "incident_disciplinaire");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "incident_disciplinaire");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "historique_statut_eleve");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "historique_statut_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "historique_statut_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "historique_statut_eleve");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "historique_scolaire");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "historique_scolaire");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "historique_scolaire");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "historique_scolaire");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "eleve_tuteur");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "eleve_tuteur");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "eleve_tuteur");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "eleve_tuteur");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "document_eleve");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "document_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "document_eleve");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "document_eleve");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "autorisation_sortie");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "autorisation_sortie");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "autorisation_sortie");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "autorisation_sortie");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "alerte_absence");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "alerte_absence");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "alerte_absence");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "alerte_absence");
        }
    }
}
