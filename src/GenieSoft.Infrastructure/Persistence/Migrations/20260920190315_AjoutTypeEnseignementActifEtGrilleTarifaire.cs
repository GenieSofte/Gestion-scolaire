using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutTypeEnseignementActifEtGrilleTarifaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "etablissement_type_enseignement_actif",
                columns: table => new
                {
                    etablissement_type_enseignement_actif_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_enseignement = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_activation = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etablissement_type_enseignement_actif", x => x.etablissement_type_enseignement_actif_id);
                    table.ForeignKey(
                        name: "FK_etablissement_type_enseignement_actif_etablissement_etablis~",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "grille_tarifaire",
                columns: table => new
                {
                    grille_tarifaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    secteur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    type_enseignement = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    montant = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grille_tarifaire", x => x.grille_tarifaire_id);
                    table.ForeignKey(
                        name: "FK_grille_tarifaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grille_tarifaire_periode_frais_periode_frais_id",
                        column: x => x.periode_frais_id,
                        principalTable: "periode_frais",
                        principalColumn: "periode_frais_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grille_tarifaire_type_frais_type_frais_id",
                        column: x => x.type_frais_id,
                        principalTable: "type_frais",
                        principalColumn: "type_frais_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000130"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement_type_enseignement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000131"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement_type_enseignement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000132"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000133"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000130"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000130"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000131"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000131"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000132"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000132"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000133"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000133"), new Guid("00000000-0000-0000-0002-000000000001"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_etablissement_type_enseignement_actif_etablissement_id_type~",
                table: "etablissement_type_enseignement_actif",
                columns: new[] { "etablissement_id", "type_enseignement" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_fra~",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "secteur", "type_enseignement" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_periode_frais_id",
                table: "grille_tarifaire",
                column: "periode_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_type_frais_id",
                table: "grille_tarifaire",
                column: "type_frais_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "etablissement_type_enseignement_actif");

            migrationBuilder.DropTable(
                name: "grille_tarifaire");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000130"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000131"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000132"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000133"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000130"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000131"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000132"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000133"));
        }
    }
}
