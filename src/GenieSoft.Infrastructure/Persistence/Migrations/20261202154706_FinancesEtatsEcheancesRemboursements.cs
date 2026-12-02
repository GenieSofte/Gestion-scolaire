using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FinancesEtatsEcheancesRemboursements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "etat",
                table: "echeancier",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Actif");

            migrationBuilder.AddColumn<DateTime>(
                name: "etat_change_le",
                table: "echeancier",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "etat_change_par",
                table: "echeancier",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_etat",
                table: "echeancier",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "pourcentage_reduction",
                table: "echeancier",
                type: "numeric(5,2)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "classe_exclue_frais",
                columns: table => new
                {
                    classe_exclue_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_classe_exclue_frais", x => x.classe_exclue_frais_id);
                    table.ForeignKey(
                        name: "FK_classe_exclue_frais_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_classe_exclue_frais_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_classe_exclue_frais_type_frais_type_frais_id",
                        column: x => x.type_frais_id,
                        principalTable: "type_frais",
                        principalColumn: "type_frais_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "echeance_frais",
                columns: table => new
                {
                    echeance_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_limite = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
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
                    table.PrimaryKey("PK_echeance_frais", x => x.echeance_frais_id);
                    table.ForeignKey(
                        name: "FK_echeance_frais_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeance_frais_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeance_frais_periode_frais_periode_frais_id",
                        column: x => x.periode_frais_id,
                        principalTable: "periode_frais",
                        principalColumn: "periode_frais_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeance_frais_type_frais_type_frais_id",
                        column: x => x.type_frais_id,
                        principalTable: "type_frais",
                        principalColumn: "type_frais_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "remboursement",
                columns: table => new
                {
                    remboursement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    montant = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    motif = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    date_remboursement = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    mode_paiement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_piece = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    effectue_par = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_remboursement", x => x.remboursement_id);
                    table.ForeignKey(
                        name: "FK_remboursement_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_remboursement_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_remboursement_mode_paiement_mode_paiement_id",
                        column: x => x.mode_paiement_id,
                        principalTable: "mode_paiement",
                        principalColumn: "mode_paiement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_remboursement_utilisateur_effectue_par",
                        column: x => x.effectue_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000170"), "reduire", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "frais", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000171"), "annuler", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "frais", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000172"), "rembourser", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "frais", null, null, null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000170"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000170"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000171"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000171"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000172"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000172"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000030601"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000170"), new Guid("00000000-0000-0000-0002-000000000004"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000030602"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000171"), new Guid("00000000-0000-0000-0002-000000000004"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000030603"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000172"), new Guid("00000000-0000-0000-0002-000000000004"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_classe_exclue_frais_classe_id",
                table: "classe_exclue_frais",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_classe_exclue_frais_etablissement_id_type_frais_id_classe_id",
                table: "classe_exclue_frais",
                columns: new[] { "etablissement_id", "type_frais_id", "classe_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_classe_exclue_frais_type_frais_id",
                table: "classe_exclue_frais",
                column: "type_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeance_frais_annee_scolaire_id",
                table: "echeance_frais",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeance_frais_periode_frais_id",
                table: "echeance_frais",
                column: "periode_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeance_frais_type_frais_id",
                table: "echeance_frais",
                column: "type_frais_id");

            migrationBuilder.CreateIndex(
                name: "ux_echeance_frais_active",
                table: "echeance_frais",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "annee_scolaire_id" },
                unique: true,
                filter: "est_supprime = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_remboursement_effectue_par",
                table: "remboursement",
                column: "effectue_par");

            migrationBuilder.CreateIndex(
                name: "IX_remboursement_eleve_id",
                table: "remboursement",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_remboursement_etablissement_id_eleve_id",
                table: "remboursement",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_remboursement_etablissement_id_numero_piece",
                table: "remboursement",
                columns: new[] { "etablissement_id", "numero_piece" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_remboursement_mode_paiement_id",
                table: "remboursement",
                column: "mode_paiement_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "classe_exclue_frais");

            migrationBuilder.DropTable(
                name: "echeance_frais");

            migrationBuilder.DropTable(
                name: "remboursement");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000170"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000171"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000172"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000030601"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000030602"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000030603"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000170"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000171"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000172"));

            migrationBuilder.DropColumn(
                name: "etat",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "etat_change_le",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "etat_change_par",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "motif_etat",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "pourcentage_reduction",
                table: "echeancier");
        }
    }
}
