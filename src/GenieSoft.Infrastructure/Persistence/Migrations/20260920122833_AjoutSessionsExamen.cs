using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutSessionsExamen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "session_examen",
                columns: table => new
                {
                    session_examen_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    etape = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_examen", x => x.session_examen_id);
                    table.ForeignKey(
                        name: "FK_session_examen_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_session_examen_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "candidat_examen",
                columns: table => new
                {
                    candidat_examen_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_examen_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resultat = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidat_examen", x => x.candidat_examen_id);
                    table.ForeignKey(
                        name: "FK_candidat_examen_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_candidat_examen_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_candidat_examen_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_candidat_examen_session_examen_session_examen_id",
                        column: x => x.session_examen_id,
                        principalTable: "session_examen",
                        principalColumn: "session_examen_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000125"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000126"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000127"), "transmettre", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000128"), "convoquer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000129"), "enregistrer_resultat", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "candidat_examen", null, null, null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000125"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000125"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000126"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000126"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000127"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000127"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000128"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000128"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000129"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000129"), new Guid("00000000-0000-0000-0002-000000000001"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_classe_id",
                table: "candidat_examen",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_eleve_id",
                table: "candidat_examen",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_etablissement_id",
                table: "candidat_examen",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_session_examen_id",
                table: "candidat_examen",
                column: "session_examen_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_session_examen_id_eleve_id",
                table: "candidat_examen",
                columns: new[] { "session_examen_id", "eleve_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_session_examen_annee_scolaire_id",
                table: "session_examen",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_session_examen_etablissement_id_type_annee_scolaire_id",
                table: "session_examen",
                columns: new[] { "etablissement_id", "type", "annee_scolaire_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidat_examen");

            migrationBuilder.DropTable(
                name: "session_examen");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000125"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000126"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000127"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000128"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000129"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000125"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000126"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000127"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000128"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000129"));
        }
    }
}
