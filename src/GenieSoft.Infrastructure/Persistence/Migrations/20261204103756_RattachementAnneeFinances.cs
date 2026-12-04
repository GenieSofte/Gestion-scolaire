using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RattachementAnneeFinances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_remuneration_enseignant_etablissement_id",
                table: "remuneration_enseignant");

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "remuneration_enseignant",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "remboursement",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "grille_tarifaire",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "depense",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_remuneration_enseignant_etablissement_id_annee_scolaire_id",
                table: "remuneration_enseignant",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_remboursement_etablissement_id_annee_scolaire_id",
                table: "remboursement",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_annee_scolaire_id",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_depense_etablissement_id_annee_scolaire_id",
                table: "depense",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            // Travail 12c : rattache les données existantes. Dépense et remboursement : l'année qui couvre leur date.
            // Tarif et rémunération : l'année qui couvre aujourd'hui (repli : la plus récente).
            migrationBuilder.Sql(@"
UPDATE depense d SET annee_scolaire_id = a.annee_scolaire_id FROM annee_scolaire a
 WHERE d.annee_scolaire_id IS NULL AND a.etablissement_id = d.etablissement_id AND a.est_supprime = false
   AND d.date_depense::date BETWEEN a.date_debut::date AND a.date_fin::date;
UPDATE remboursement r SET annee_scolaire_id = a.annee_scolaire_id FROM annee_scolaire a
 WHERE r.annee_scolaire_id IS NULL AND a.etablissement_id = r.etablissement_id AND a.est_supprime = false
   AND r.date_remboursement::date BETWEEN a.date_debut::date AND a.date_fin::date;
UPDATE grille_tarifaire g SET annee_scolaire_id = (
   SELECT a.annee_scolaire_id FROM annee_scolaire a WHERE a.etablissement_id = g.etablissement_id AND a.est_supprime = false
   ORDER BY (CURRENT_DATE BETWEEN a.date_debut::date AND a.date_fin::date) DESC, a.date_debut DESC LIMIT 1)
 WHERE g.annee_scolaire_id IS NULL AND g.etablissement_id IS NOT NULL;
UPDATE remuneration_enseignant m SET annee_scolaire_id = (
   SELECT a.annee_scolaire_id FROM annee_scolaire a WHERE a.etablissement_id = m.etablissement_id AND a.est_supprime = false
   ORDER BY (CURRENT_DATE BETWEEN a.date_debut::date AND a.date_fin::date) DESC, a.date_debut DESC LIMIT 1)
 WHERE m.annee_scolaire_id IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_remuneration_enseignant_etablissement_id_annee_scolaire_id",
                table: "remuneration_enseignant");

            migrationBuilder.DropIndex(
                name: "IX_remboursement_etablissement_id_annee_scolaire_id",
                table: "remboursement");

            migrationBuilder.DropIndex(
                name: "IX_grille_tarifaire_etablissement_id_annee_scolaire_id",
                table: "grille_tarifaire");

            migrationBuilder.DropIndex(
                name: "IX_depense_etablissement_id_annee_scolaire_id",
                table: "depense");

            migrationBuilder.DropColumn(
                name: "annee_scolaire_id",
                table: "remuneration_enseignant");

            migrationBuilder.DropColumn(
                name: "annee_scolaire_id",
                table: "remboursement");

            migrationBuilder.DropColumn(
                name: "annee_scolaire_id",
                table: "grille_tarifaire");

            migrationBuilder.DropColumn(
                name: "annee_scolaire_id",
                table: "depense");

            migrationBuilder.CreateIndex(
                name: "IX_remuneration_enseignant_etablissement_id",
                table: "remuneration_enseignant",
                column: "etablissement_id");
        }
    }
}
