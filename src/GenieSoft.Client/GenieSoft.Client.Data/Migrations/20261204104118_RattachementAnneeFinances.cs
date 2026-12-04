using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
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
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "remboursement",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "grille_tarifaire",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "depense",
                type: "TEXT",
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

            // Travail 12c : même rattachement que le serveur, pour les données déjà présentes sur le poste.
            migrationBuilder.Sql(@"UPDATE depense SET annee_scolaire_id = (SELECT a.annee_scolaire_id FROM annee_scolaire a WHERE a.etablissement_id = depense.etablissement_id AND date(depense.date_depense) BETWEEN date(a.date_debut) AND date(a.date_fin) LIMIT 1) WHERE annee_scolaire_id IS NULL;
UPDATE remboursement SET annee_scolaire_id = (SELECT a.annee_scolaire_id FROM annee_scolaire a WHERE a.etablissement_id = remboursement.etablissement_id AND date(remboursement.date_remboursement) BETWEEN date(a.date_debut) AND date(a.date_fin) LIMIT 1) WHERE annee_scolaire_id IS NULL;
UPDATE grille_tarifaire SET annee_scolaire_id = (SELECT a.annee_scolaire_id FROM annee_scolaire a WHERE a.etablissement_id = grille_tarifaire.etablissement_id AND 1=1 ORDER BY (date('now') BETWEEN date(a.date_debut) AND date(a.date_fin)) DESC, a.date_debut DESC LIMIT 1) WHERE annee_scolaire_id IS NULL;
UPDATE remuneration_enseignant SET annee_scolaire_id = (SELECT a.annee_scolaire_id FROM annee_scolaire a WHERE a.etablissement_id = remuneration_enseignant.etablissement_id AND 1=1 ORDER BY (date('now') BETWEEN date(a.date_debut) AND date(a.date_fin)) DESC, a.date_debut DESC LIMIT 1) WHERE annee_scolaire_id IS NULL;");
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
