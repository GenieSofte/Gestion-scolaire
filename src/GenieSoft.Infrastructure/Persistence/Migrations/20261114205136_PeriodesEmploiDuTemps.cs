using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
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
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "periode_edt",
                columns: table => new
                {
                    periode_edt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_debut = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_fin = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    libelle = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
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

            // Données (même règle que la migration poste du même nom) : une période « Année entière » par (classe, année) ayant des créneaux,
            // Id = PeriodeEdt.IdAnneeEntiere (4 premiers groupes de la classe + dernier groupe de l'année), créneaux rattachés. Rejouable.
            // Le serveur, lui, inscrit aussi ces lignes au journal de tirage, horodatées, pour qu'un poste installé plus tard les reçoive.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE periodes_creees AS
                SELECT DISTINCT (left(c.classe_id::text, 24) || right(c.annee_scolaire_id::text, 12))::uuid AS periode_edt_id,
                       c.classe_id, c.annee_scolaire_id, c.etablissement_id, a.date_debut, a.date_fin
                FROM creneau_edt c JOIN annee_scolaire a ON a.annee_scolaire_id = c.annee_scolaire_id
                WHERE NOT EXISTS (SELECT 1 FROM periode_edt p
                                  WHERE p.periode_edt_id = (left(c.classe_id::text, 24) || right(c.annee_scolaire_id::text, 12))::uuid);

                INSERT INTO periode_edt (periode_edt_id, classe_id, annee_scolaire_id, date_debut, date_fin, libelle, date_creation,
                                         est_supprime, horodatages_champs, etablissement_id)
                SELECT periode_edt_id, classe_id, annee_scolaire_id, date_debut, date_fin, 'Année entière', now(), false,
                       '{"EtablissementId":"2026-11-14T00:00:00Z","ClasseId":"2026-11-14T00:00:00Z","AnneeScolaireId":"2026-11-14T00:00:00Z","DateDebut":"2026-11-14T00:00:00Z","DateFin":"2026-11-14T00:00:00Z","Libelle":"2026-11-14T00:00:00Z","EstSupprime":"2026-11-14T00:00:00Z"}',
                       etablissement_id
                FROM periodes_creees;

                INSERT INTO changement_serveur (changement_serveur_id, etablissement_id, nom_table, enregistrement_id, type_operation, id_changement_client, date_application)
                SELECT gen_random_uuid(), etablissement_id, 'periodeedt', periode_edt_id, 'Creation', gen_random_uuid(), now() FROM periodes_creees;

                WITH rattaches AS (
                    UPDATE creneau_edt c
                    SET periode_edt_id = (left(c.classe_id::text, 24) || right(c.annee_scolaire_id::text, 12))::uuid,
                        horodatages_champs = jsonb_set(coalesce(nullif(c.horodatages_champs, ''), '{}')::jsonb, '{PeriodeEdtId}', '"2026-11-14T00:00:00Z"')::text
                    WHERE c.periode_edt_id IS NULL
                      AND EXISTS (SELECT 1 FROM periode_edt p
                                  WHERE p.periode_edt_id = (left(c.classe_id::text, 24) || right(c.annee_scolaire_id::text, 12))::uuid)
                    RETURNING c.creneau_id, c.etablissement_id)
                INSERT INTO changement_serveur (changement_serveur_id, etablissement_id, nom_table, enregistrement_id, type_operation, id_changement_client, date_application)
                SELECT gen_random_uuid(), etablissement_id, 'creneauedt', creneau_id, 'Modification', gen_random_uuid(), now() FROM rattaches;

                DROP TABLE periodes_creees;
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
