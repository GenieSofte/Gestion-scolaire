using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutVisuelOfficiel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "signature_numerique_carte",
                table: "etablissement",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "visuel_officiel",
                columns: table => new
                {
                    visuel_officiel_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    contenu = table.Column<byte[]>(type: "bytea", nullable: false),
                    largeur = table.Column<int>(type: "integer", nullable: false),
                    hauteur = table.Column<int>(type: "integer", nullable: false),
                    empreinte = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    depose_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    depose_par_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    est_supprime = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "uuid", nullable: true),
                    horodatages_champs = table.Column<string>(type: "text", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_visuel_officiel", x => x.visuel_officiel_id);
                    table.ForeignKey(
                        name: "FK_visuel_officiel_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_visuel_officiel_utilisateur_depose_par_id",
                        column: x => x.depose_par_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[] { new Guid("00000000-0000-0000-0003-000000000168"), "signature_gerer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement", null, null, null });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[] { new Guid("00000000-0000-0000-0004-000000000168"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000168"), new Guid("00000000-0000-0000-0002-000000000001"), null, null });

            migrationBuilder.CreateIndex(
                name: "IX_visuel_officiel_depose_par_id",
                table: "visuel_officiel",
                column: "depose_par_id");

            migrationBuilder.CreateIndex(
                name: "IX_visuel_officiel_etablissement_id_type",
                table: "visuel_officiel",
                columns: new[] { "etablissement_id", "type" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "visuel_officiel");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000168"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000168"));

            migrationBuilder.DropColumn(
                name: "signature_numerique_carte",
                table: "etablissement");
        }
    }
}
