using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class PeriodesEmploiDuTemps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "periode_edt_id",
                table: "creneau_edt",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "periode_edt",
                columns: table => new
                {
                    periode_edt_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    date_debut = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_fin = table.Column<DateTime>(type: "TEXT", nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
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
                    table.PrimaryKey("PK_periode_edt", x => x.periode_edt_id);
                    table.ForeignKey(
                        name: "FK_periode_edt_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_periode_edt_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_periode_edt_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_creneau_edt_periode_edt_id",
                table: "creneau_edt",
                column: "periode_edt_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_edt_annee_scolaire_id",
                table: "periode_edt",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_edt_classe_id",
                table: "periode_edt",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_edt_etablissement_id_classe_id_date_debut",
                table: "periode_edt",
                columns: new[] { "etablissement_id", "classe_id", "date_debut" });

            // Données (même règle que la migration serveur du même nom) : une période « Année entière » par (classe, année) ayant des créneaux,
            // Id = PeriodeEdt.IdAnneeEntiere (4 premiers groupes de la classe + dernier groupe de l'année, en majuscules comme EF les écrit),
            // créneaux rattachés. Le serveur produit la même ligne : pas de doublon à la synchronisation. Rejouable.
            migrationBuilder.Sql("""
                INSERT INTO periode_edt (periode_edt_id, classe_id, annee_scolaire_id, date_debut, date_fin, libelle, date_creation,
                                         est_supprime, horodatages_champs, etablissement_id)
                SELECT DISTINCT upper(substr(c.classe_id, 1, 24) || substr(c.annee_scolaire_id, 25, 12)), c.classe_id, c.annee_scolaire_id,
                       a.date_debut, a.date_fin, 'Année entière', CURRENT_TIMESTAMP, 0, '{}', c.etablissement_id
                FROM creneau_edt c JOIN annee_scolaire a ON a.annee_scolaire_id = c.annee_scolaire_id
                WHERE NOT EXISTS (SELECT 1 FROM periode_edt p
                                  WHERE p.periode_edt_id = upper(substr(c.classe_id, 1, 24) || substr(c.annee_scolaire_id, 25, 12)));

                UPDATE creneau_edt
                SET periode_edt_id = upper(substr(classe_id, 1, 24) || substr(annee_scolaire_id, 25, 12))
                WHERE periode_edt_id IS NULL
                  AND EXISTS (SELECT 1 FROM periode_edt p
                              WHERE p.periode_edt_id = upper(substr(creneau_edt.classe_id, 1, 24) || substr(creneau_edt.annee_scolaire_id, 25, 12)));
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_creneau_edt_periode_edt_periode_edt_id",
                table: "creneau_edt",
                column: "periode_edt_id",
                principalTable: "periode_edt",
                principalColumn: "periode_edt_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_creneau_edt_periode_edt_periode_edt_id",
                table: "creneau_edt");

            migrationBuilder.DropTable(
                name: "periode_edt");

            migrationBuilder.DropIndex(
                name: "IX_creneau_edt_periode_edt_id",
                table: "creneau_edt");

            migrationBuilder.DropColumn(
                name: "periode_edt_id",
                table: "creneau_edt");
        }
    }
}
