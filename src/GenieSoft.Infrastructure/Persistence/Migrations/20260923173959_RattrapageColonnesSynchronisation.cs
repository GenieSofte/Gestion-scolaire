using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RattrapageColonnesSynchronisation : Migration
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
