using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Synchronisation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appareil",
                columns: table => new
                {
                    appareil_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom_appareil = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    type_appareil = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    derniere_sync = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appareil", x => x.appareil_id);
                    table.ForeignKey(
                        name: "FK_appareil_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_conflit",
                columns: table => new
                {
                    conflit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom_table = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    enregistrement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    appareil_source_1 = table.Column<Guid>(type: "uuid", nullable: true),
                    appareil_source_2 = table.Column<Guid>(type: "uuid", nullable: true),
                    donnees_conflit = table.Column<string>(type: "jsonb", nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    detecte_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resolu_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    resolu_par = table.Column<Guid>(type: "uuid", nullable: true),
                    journal_audit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_conflit", x => x.conflit_id);
                    table.ForeignKey(
                        name: "FK_journal_conflit_appareil_appareil_source_1",
                        column: x => x.appareil_source_1,
                        principalTable: "appareil",
                        principalColumn: "appareil_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_journal_conflit_appareil_appareil_source_2",
                        column: x => x.appareil_source_2,
                        principalTable: "appareil",
                        principalColumn: "appareil_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_journal_conflit_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_conflit_utilisateur_resolu_par",
                        column: x => x.resolu_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "journal_synchronisation",
                columns: table => new
                {
                    sync_log_id = table.Column<Guid>(type: "uuid", nullable: false),
                    appareil_id = table.Column<Guid>(type: "uuid", nullable: false),
                    debut_sync = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fin_sync = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    enregistrements_pousses = table.Column<int>(type: "integer", nullable: true),
                    enregistrements_tires = table.Column<int>(type: "integer", nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_synchronisation", x => x.sync_log_id);
                    table.ForeignKey(
                        name: "FK_journal_synchronisation_appareil_appareil_id",
                        column: x => x.appareil_id,
                        principalTable: "appareil",
                        principalColumn: "appareil_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_synchronisation_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000101"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "appareil", null },
                    { new Guid("00000000-0000-0000-0003-000000000102"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "appareil", null },
                    { new Guid("00000000-0000-0000-0003-000000000103"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "journal_synchronisation", null },
                    { new Guid("00000000-0000-0000-0003-000000000104"), "commencer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "journal_synchronisation", null },
                    { new Guid("00000000-0000-0000-0003-000000000105"), "terminer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "journal_synchronisation", null },
                    { new Guid("00000000-0000-0000-0003-000000000106"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "journal_conflit", null },
                    { new Guid("00000000-0000-0000-0003-000000000107"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "journal_conflit", null },
                    { new Guid("00000000-0000-0000-0003-000000000108"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "journal_conflit", null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000101"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000101"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000102"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000102"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000103"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000103"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000104"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000104"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000105"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000105"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000106"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000106"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000107"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000107"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000108"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000108"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_appareil_etablissement_id",
                table: "appareil",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_appareil_source_1",
                table: "journal_conflit",
                column: "appareil_source_1");

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_appareil_source_2",
                table: "journal_conflit",
                column: "appareil_source_2");

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_etablissement_id_statut",
                table: "journal_conflit",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_resolu_par",
                table: "journal_conflit",
                column: "resolu_par");

            migrationBuilder.CreateIndex(
                name: "IX_journal_synchronisation_appareil_id",
                table: "journal_synchronisation",
                column: "appareil_id");

            migrationBuilder.CreateIndex(
                name: "IX_journal_synchronisation_etablissement_id_appareil_id",
                table: "journal_synchronisation",
                columns: new[] { "etablissement_id", "appareil_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "journal_conflit");

            migrationBuilder.DropTable(
                name: "journal_synchronisation");

            migrationBuilder.DropTable(
                name: "appareil");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000101"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000102"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000103"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000104"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000105"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000106"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000107"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000108"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000101"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000102"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000103"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000104"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000105"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000106"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000107"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000108"));
        }
    }
}
