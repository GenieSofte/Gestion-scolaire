using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutPermissionsModifierArchiverReferentiels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_fra~",
                table: "grille_tarifaire");

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "type_evaluation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "periode_notation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "grille_tarifaire",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000136"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "annee_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000137"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "annee_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000138"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000139"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000140"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "niveau_classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000141"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "niveau_classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000142"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000143"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000144"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000145"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000146"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000147"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000136"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000136"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000137"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000137"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000138"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000138"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000139"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000139"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000140"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000140"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000141"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000141"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000142"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000142"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000143"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000143"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000144"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000144"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000145"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000145"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000146"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000146"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000147"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000147"), new Guid("00000000-0000-0000-0002-000000000001"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_fra~",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "secteur", "type_enseignement" },
                unique: true,
                filter: "est_supprime = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_fra~",
                table: "grille_tarifaire");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000136"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000137"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000138"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000139"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000140"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000141"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000142"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000143"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000144"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000145"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000146"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000147"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000136"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000137"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000138"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000139"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000140"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000141"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000142"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000143"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000144"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000145"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000146"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000147"));

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "type_evaluation");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "periode_notation");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "grille_tarifaire");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_fra~",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "secteur", "type_enseignement" },
                unique: true);
        }
    }
}
