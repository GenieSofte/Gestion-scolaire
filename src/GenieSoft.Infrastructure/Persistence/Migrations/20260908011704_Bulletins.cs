using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Bulletins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bulletin",
                columns: table => new
                {
                    bulletin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    inscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    chemin_fichier = table.Column<string>(type: "text", nullable: true),
                    genere_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bulletin", x => x.bulletin_id);
                    table.ForeignKey(
                        name: "FK_bulletin_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_inscription_inscription_id",
                        column: x => x.inscription_id,
                        principalTable: "inscription",
                        principalColumn: "inscription_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_periode_notation_periode_id",
                        column: x => x.periode_id,
                        principalTable: "periode_notation",
                        principalColumn: "periode_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_utilisateur_genere_par",
                        column: x => x.genere_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "gabarit_bulletin",
                columns: table => new
                {
                    gabarit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    entete_html = table.Column<string>(type: "text", nullable: true),
                    pied_page_html = table.Column<string>(type: "text", nullable: true),
                    configuration_mise_page = table.Column<string>(type: "jsonb", nullable: true),
                    par_defaut = table.Column<bool>(type: "boolean", nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    validation_avant_publication = table.Column<bool>(type: "boolean", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gabarit_bulletin", x => x.gabarit_id);
                    table.ForeignKey(
                        name: "FK_gabarit_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ligne_bulletin",
                columns: table => new
                {
                    ligne_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bulletin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    matiere_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nom_matiere = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    coefficient = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    nom_enseignant = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    moyenne_eleve = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    moyenne_classe = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    rang_matiere = table.Column<int>(type: "integer", nullable: true),
                    appreciation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ligne_bulletin", x => x.ligne_id);
                    table.ForeignKey(
                        name: "FK_ligne_bulletin_bulletin_bulletin_id",
                        column: x => x.bulletin_id,
                        principalTable: "bulletin",
                        principalColumn: "bulletin_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ligne_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ligne_bulletin_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "synthese_bulletin",
                columns: table => new
                {
                    synthese_bulletin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bulletin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    moyenne_generale = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    moyenne_classe = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    rang = table.Column<int>(type: "integer", nullable: true),
                    effectif_classe = table.Column<int>(type: "integer", nullable: true),
                    commentaire_direction = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    decision = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_synthese_bulletin", x => x.synthese_bulletin_id);
                    table.ForeignKey(
                        name: "FK_synthese_bulletin_bulletin_bulletin_id",
                        column: x => x.bulletin_id,
                        principalTable: "bulletin",
                        principalColumn: "bulletin_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "gabarit_bulletin",
                columns: new[] { "gabarit_id", "configuration_mise_page", "date_creation", "date_modification", "entete_html", "etablissement_id", "nom", "par_defaut", "pied_page_html", "systeme", "validation_avant_publication" },
                values: new object[] { new Guid("00000000-0000-0000-0005-000000000001"), null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "Gabarit standard", true, null, true, false });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000096"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "gabarit_bulletin", null },
                    { new Guid("00000000-0000-0000-0003-000000000097"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "gabarit_bulletin", null },
                    { new Guid("00000000-0000-0000-0003-000000000098"), "generer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "bulletin", null },
                    { new Guid("00000000-0000-0000-0003-000000000099"), "publier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "bulletin", null },
                    { new Guid("00000000-0000-0000-0003-000000000100"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "bulletin", null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000096"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000096"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000097"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000097"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000098"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000098"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000099"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000099"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000100"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000100"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_classe_id",
                table: "bulletin",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_eleve_id",
                table: "bulletin",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_etablissement_id_eleve_id_periode_id",
                table: "bulletin",
                columns: new[] { "etablissement_id", "eleve_id", "periode_id" });

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_genere_par",
                table: "bulletin",
                column: "genere_par");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_inscription_id_periode_id_version",
                table: "bulletin",
                columns: new[] { "inscription_id", "periode_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_periode_id",
                table: "bulletin",
                column: "periode_id");

            migrationBuilder.CreateIndex(
                name: "IX_gabarit_bulletin_etablissement_id",
                table: "gabarit_bulletin",
                column: "etablissement_id",
                unique: true,
                filter: "par_defaut = true AND etablissement_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ligne_bulletin_bulletin_id",
                table: "ligne_bulletin",
                column: "bulletin_id");

            migrationBuilder.CreateIndex(
                name: "IX_ligne_bulletin_etablissement_id",
                table: "ligne_bulletin",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_ligne_bulletin_matiere_id",
                table: "ligne_bulletin",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_bulletin_bulletin_id",
                table: "synthese_bulletin",
                column: "bulletin_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_synthese_bulletin_etablissement_id",
                table: "synthese_bulletin",
                column: "etablissement_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "gabarit_bulletin");

            migrationBuilder.DropTable(
                name: "ligne_bulletin");

            migrationBuilder.DropTable(
                name: "synthese_bulletin");

            migrationBuilder.DropTable(
                name: "bulletin");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000096"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000097"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000098"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000099"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000100"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000096"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000097"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000098"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000099"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000100"));
        }
    }
}
