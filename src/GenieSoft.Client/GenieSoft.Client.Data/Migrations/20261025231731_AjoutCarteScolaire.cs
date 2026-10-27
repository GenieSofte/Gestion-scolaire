using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutCarteScolaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "couleur_carte",
                table: "etablissement",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "vert");

            migrationBuilder.CreateTable(
                name: "carte_scolaire",
                columns: table => new
                {
                    carte_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    inscription_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    rang = table.Column<int>(type: "INTEGER", nullable: false),
                    numero = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    emise_le = table.Column<DateTime>(type: "TEXT", nullable: false),
                    emise_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    motif_fin_validite = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    fin_validite_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_carte_scolaire", x => x.carte_scolaire_id);
                    table.ForeignKey(
                        name: "FK_carte_scolaire_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_carte_scolaire_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_carte_scolaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_carte_scolaire_inscription_inscription_id",
                        column: x => x.inscription_id,
                        principalTable: "inscription",
                        principalColumn: "inscription_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_carte_scolaire_utilisateur_emise_par_id",
                        column: x => x.emise_par_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000166"), "emettre", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "carte_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000167"), "remplacer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "carte_scolaire", null, null, null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000166"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000166"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000167"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000167"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000020501"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000166"), new Guid("00000000-0000-0000-0002-000000000003"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000020502"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000167"), new Guid("00000000-0000-0000-0002-000000000003"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_annee_scolaire_id",
                table: "carte_scolaire",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_eleve_id_annee_scolaire_id",
                table: "carte_scolaire",
                columns: new[] { "eleve_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_emise_par_id",
                table: "carte_scolaire",
                column: "emise_par_id");

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_etablissement_id",
                table: "carte_scolaire",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_carte_scolaire_inscription_id",
                table: "carte_scolaire",
                column: "inscription_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "carte_scolaire");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000166"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000167"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000020501"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000020502"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000166"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000167"));

            migrationBuilder.DropColumn(
                name: "couleur_carte",
                table: "etablissement");
        }
    }
}
