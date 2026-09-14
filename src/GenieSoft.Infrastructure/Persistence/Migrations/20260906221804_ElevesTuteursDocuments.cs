using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ElevesTuteursDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "historique_scolaire",
                columns: table => new
                {
                    historique_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    annee_scolaire = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nom_etablissement = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    niveau_classe = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    moyenne_generale = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    rang = table.Column<int>(type: "integer", nullable: true),
                    decision = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historique_scolaire", x => x.historique_id);
                    table.ForeignKey(
                        name: "FK_historique_scolaire_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_scolaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "historique_statut_eleve",
                columns: table => new
                {
                    historique_statut_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ancien_statut = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nouveau_statut = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    change_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_changement = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historique_statut_eleve", x => x.historique_statut_id);
                    table.ForeignKey(
                        name: "FK_historique_statut_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_statut_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_statut_eleve_utilisateur_change_par",
                        column: x => x.change_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "tuteur",
                columns: table => new
                {
                    tuteur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prenom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    lien_parente = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    telephone_principal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    telephone_secondaire = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    est_payeur = table.Column<bool>(type: "boolean", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tuteur", x => x.tuteur_id);
                    table.ForeignKey(
                        name: "FK_tuteur_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_document",
                columns: table => new
                {
                    type_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    obligatoire = table.Column<bool>(type: "boolean", nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_document", x => x.type_document_id);
                    table.ForeignKey(
                        name: "FK_type_document_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "eleve_tuteur",
                columns: table => new
                {
                    eleve_tuteur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tuteur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    contact_urgence = table.Column<bool>(type: "boolean", nullable: false),
                    ordre_priorite = table.Column<int>(type: "integer", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eleve_tuteur", x => x.eleve_tuteur_id);
                    table.ForeignKey(
                        name: "FK_eleve_tuteur_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eleve_tuteur_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eleve_tuteur_tuteur_tuteur_id",
                        column: x => x.tuteur_id,
                        principalTable: "tuteur",
                        principalColumn: "tuteur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_eleve",
                columns: table => new
                {
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    chemin_fichier = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    fourni = table.Column<bool>(type: "boolean", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_eleve", x => x.document_id);
                    table.ForeignKey(
                        name: "FK_document_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_eleve_type_document_type_document_id",
                        column: x => x.type_document_id,
                        principalTable: "type_document",
                        principalColumn: "type_document_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000048"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "tuteur", null },
                    { new Guid("00000000-0000-0000-0003-000000000049"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "tuteur", null },
                    { new Guid("00000000-0000-0000-0003-000000000050"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "eleve_tuteur", null },
                    { new Guid("00000000-0000-0000-0003-000000000051"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "eleve_tuteur", null },
                    { new Guid("00000000-0000-0000-0003-000000000052"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_document", null },
                    { new Guid("00000000-0000-0000-0003-000000000053"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_document", null },
                    { new Guid("00000000-0000-0000-0003-000000000054"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "document_eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000055"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "document_eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000056"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "historique_scolaire", null },
                    { new Guid("00000000-0000-0000-0003-000000000057"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "historique_scolaire", null },
                    { new Guid("00000000-0000-0000-0003-000000000058"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000059"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "historique_statut_eleve", null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000048"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000048"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000049"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000049"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000050"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000050"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000051"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000051"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000052"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000052"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000053"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000053"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000054"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000054"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000055"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000055"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000056"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000056"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000057"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000057"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000058"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000058"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000059"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000059"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_document_eleve_eleve_id",
                table: "document_eleve",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_eleve_etablissement_id_eleve_id",
                table: "document_eleve",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_document_eleve_type_document_id",
                table: "document_eleve",
                column: "type_document_id");

            migrationBuilder.CreateIndex(
                name: "IX_eleve_tuteur_eleve_id_tuteur_id",
                table: "eleve_tuteur",
                columns: new[] { "eleve_id", "tuteur_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_eleve_tuteur_etablissement_id",
                table: "eleve_tuteur",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_eleve_tuteur_tuteur_id",
                table: "eleve_tuteur",
                column: "tuteur_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_scolaire_eleve_id",
                table: "historique_scolaire",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_scolaire_etablissement_id",
                table: "historique_scolaire",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_statut_eleve_change_par",
                table: "historique_statut_eleve",
                column: "change_par");

            migrationBuilder.CreateIndex(
                name: "IX_historique_statut_eleve_eleve_id_date_changement",
                table: "historique_statut_eleve",
                columns: new[] { "eleve_id", "date_changement" });

            migrationBuilder.CreateIndex(
                name: "IX_historique_statut_eleve_etablissement_id",
                table: "historique_statut_eleve",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_tuteur_etablissement_id_telephone_principal",
                table: "tuteur",
                columns: new[] { "etablissement_id", "telephone_principal" });

            migrationBuilder.CreateIndex(
                name: "IX_type_document_etablissement_id",
                table: "type_document",
                column: "etablissement_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "document_eleve");

            migrationBuilder.DropTable(
                name: "eleve_tuteur");

            migrationBuilder.DropTable(
                name: "historique_scolaire");

            migrationBuilder.DropTable(
                name: "historique_statut_eleve");

            migrationBuilder.DropTable(
                name: "type_document");

            migrationBuilder.DropTable(
                name: "tuteur");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000048"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000049"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000050"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000051"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000052"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000053"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000054"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000055"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000056"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000057"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000058"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000059"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000048"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000049"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000050"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000051"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000052"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000053"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000054"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000055"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000056"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000057"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000058"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000059"));
        }
    }
}
