using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutParametresAcademiquesEtablissementEtJournalAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "blocage_bulletin_si_impaye",
                table: "etablissement",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "capacite_max_classe",
                table: "etablissement",
                type: "integer",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<int>(
                name: "delai_justification_absence_jours",
                table: "etablissement",
                type: "integer",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<bool>(
                name: "generation_matricule_automatique",
                table: "etablissement",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "seuil_moyenne_passage",
                table: "etablissement",
                type: "numeric(4,2)",
                nullable: false,
                defaultValue: 10m);

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[] { new Guid("00000000-0000-0000-0003-000000000134"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_audit", null, null, null });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[] { new Guid("00000000-0000-0000-0004-000000000134"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000134"), new Guid("00000000-0000-0000-0002-000000000001"), null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000134"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000134"));

            migrationBuilder.DropColumn(
                name: "blocage_bulletin_si_impaye",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "capacite_max_classe",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "delai_justification_absence_jours",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "generation_matricule_automatique",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "seuil_moyenne_passage",
                table: "etablissement");
        }
    }
}
