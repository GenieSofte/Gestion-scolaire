using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Finances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mode_paiement",
                columns: table => new
                {
                    mode_paiement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mode_paiement", x => x.mode_paiement_id);
                    table.ForeignKey(
                        name: "FK_mode_paiement_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "periode_frais",
                columns: table => new
                {
                    periode_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_periode_frais", x => x.periode_frais_id);
                    table.ForeignKey(
                        name: "FK_periode_frais_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recu",
                columns: table => new
                {
                    recu_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_recu = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    paiement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    montant = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    motif = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    date_emission = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    emis_par = table.Column<Guid>(type: "uuid", nullable: true),
                    annule = table.Column<bool>(type: "boolean", nullable: false),
                    motif_annulation = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recu", x => x.recu_id);
                    table.ForeignKey(
                        name: "FK_recu_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recu_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recu_utilisateur_emis_par",
                        column: x => x.emis_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "synthese_financiere_eleve",
                columns: table => new
                {
                    synthese_financiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    total_du = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    total_paye = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    solde_restant = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    statut_paiement = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_synthese_financiere_eleve", x => x.synthese_financiere_id);
                    table.ForeignKey(
                        name: "FK_synthese_financiere_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_financiere_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_frais",
                columns: table => new
                {
                    type_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    obligatoire = table.Column<bool>(type: "boolean", nullable: false),
                    recurrent = table.Column<bool>(type: "boolean", nullable: false),
                    montant_defaut = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_frais", x => x.type_frais_id);
                    table.ForeignKey(
                        name: "FK_type_frais_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "echeancier",
                columns: table => new
                {
                    echeancier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_frais_id = table.Column<Guid>(type: "uuid", nullable: false),
                    montant_total = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    echeance = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    montant_paye = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    solde = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_echeancier", x => x.echeancier_id);
                    table.ForeignKey(
                        name: "FK_echeancier_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeancier_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeancier_periode_frais_periode_frais_id",
                        column: x => x.periode_frais_id,
                        principalTable: "periode_frais",
                        principalColumn: "periode_frais_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeancier_type_frais_type_frais_id",
                        column: x => x.type_frais_id,
                        principalTable: "type_frais",
                        principalColumn: "type_frais_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "paiement",
                columns: table => new
                {
                    paiement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    echeancier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    montant = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    date_paiement = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    mode_paiement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference_transaction = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    recu_id = table.Column<Guid>(type: "uuid", nullable: true),
                    enregistre_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paiement", x => x.paiement_id);
                    table.ForeignKey(
                        name: "FK_paiement_echeancier_echeancier_id",
                        column: x => x.echeancier_id,
                        principalTable: "echeancier",
                        principalColumn: "echeancier_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_mode_paiement_mode_paiement_id",
                        column: x => x.mode_paiement_id,
                        principalTable: "mode_paiement",
                        principalColumn: "mode_paiement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_recu_recu_id",
                        column: x => x.recu_id,
                        principalTable: "recu",
                        principalColumn: "recu_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_paiement_utilisateur_enregistre_par",
                        column: x => x.enregistre_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000083"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_frais", null },
                    { new Guid("00000000-0000-0000-0003-000000000084"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_frais", null },
                    { new Guid("00000000-0000-0000-0003-000000000085"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "periode_frais", null },
                    { new Guid("00000000-0000-0000-0003-000000000086"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "periode_frais", null },
                    { new Guid("00000000-0000-0000-0003-000000000087"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "mode_paiement", null },
                    { new Guid("00000000-0000-0000-0003-000000000088"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "mode_paiement", null },
                    { new Guid("00000000-0000-0000-0003-000000000089"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "echeancier", null },
                    { new Guid("00000000-0000-0000-0003-000000000090"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "echeancier", null },
                    { new Guid("00000000-0000-0000-0003-000000000091"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "paiement", null },
                    { new Guid("00000000-0000-0000-0003-000000000092"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "paiement", null },
                    { new Guid("00000000-0000-0000-0003-000000000093"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "recu", null },
                    { new Guid("00000000-0000-0000-0003-000000000094"), "annuler", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "recu", null },
                    { new Guid("00000000-0000-0000-0003-000000000095"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "synthese_financiere", null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000083"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000083"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000084"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000084"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000085"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000085"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000086"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000086"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000087"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000087"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000088"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000088"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000089"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000089"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000090"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000090"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000091"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000091"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000092"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000092"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000093"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000093"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000094"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000094"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000095"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000095"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_eleve_id",
                table: "echeancier",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_etablissement_id_eleve_id",
                table: "echeancier",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_etablissement_id_statut",
                table: "echeancier",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_periode_frais_id",
                table: "echeancier",
                column: "periode_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_type_frais_id",
                table: "echeancier",
                column: "type_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_mode_paiement_etablissement_id",
                table: "mode_paiement",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_echeancier_id",
                table: "paiement",
                column: "echeancier_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_eleve_id",
                table: "paiement",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_enregistre_par",
                table: "paiement",
                column: "enregistre_par");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_etablissement_id_eleve_id_date_paiement",
                table: "paiement",
                columns: new[] { "etablissement_id", "eleve_id", "date_paiement" });

            migrationBuilder.CreateIndex(
                name: "IX_paiement_mode_paiement_id",
                table: "paiement",
                column: "mode_paiement_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_recu_id",
                table: "paiement",
                column: "recu_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_frais_etablissement_id",
                table: "periode_frais",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_recu_eleve_id",
                table: "recu",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_recu_emis_par",
                table: "recu",
                column: "emis_par");

            migrationBuilder.CreateIndex(
                name: "IX_recu_etablissement_id_numero_recu",
                table: "recu",
                columns: new[] { "etablissement_id", "numero_recu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_synthese_financiere_eleve_eleve_id",
                table: "synthese_financiere_eleve",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_financiere_eleve_etablissement_id_eleve_id",
                table: "synthese_financiere_eleve",
                columns: new[] { "etablissement_id", "eleve_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_synthese_financiere_eleve_etablissement_id_statut_paiement",
                table: "synthese_financiere_eleve",
                columns: new[] { "etablissement_id", "statut_paiement" });

            migrationBuilder.CreateIndex(
                name: "IX_type_frais_etablissement_id",
                table: "type_frais",
                column: "etablissement_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "paiement");

            migrationBuilder.DropTable(
                name: "synthese_financiere_eleve");

            migrationBuilder.DropTable(
                name: "echeancier");

            migrationBuilder.DropTable(
                name: "mode_paiement");

            migrationBuilder.DropTable(
                name: "recu");

            migrationBuilder.DropTable(
                name: "periode_frais");

            migrationBuilder.DropTable(
                name: "type_frais");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000083"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000084"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000085"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000086"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000087"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000088"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000089"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000090"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000091"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000092"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000093"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000094"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000095"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000083"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000084"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000085"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000086"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000087"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000088"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000089"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000090"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000091"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000092"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000093"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000094"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000095"));
        }
    }
}
