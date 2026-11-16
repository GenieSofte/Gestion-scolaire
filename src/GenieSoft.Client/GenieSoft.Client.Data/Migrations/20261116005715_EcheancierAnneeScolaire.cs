using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class EcheancierAnneeScolaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "annee_scolaire_id",
                table: "echeancier",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_etablissement_id_annee_scolaire_id",
                table: "echeancier",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            // Données (même règle que la migration serveur du même nom, RAPPORT.md §153) : chaque échéancier sans année reçoit, dans l'ordre,
            // l'année d'une inscription de l'élève qui couvre son échéance, puis sa date de création ; à défaut l'année active
            // (celle qui couvre aujourd'hui) ; à défaut la plus récente. Rien n'est supprimé ; rejouable (seules les lignes sans année).
            // Les échéanciers pas encore envoyés : voir GenieSoftLocalDbContext.EnfilerAnneesEcheanciersMigrees.
            migrationBuilder.Sql("""
                UPDATE echeancier
                SET annee_scolaire_id = coalesce(
                        (SELECT a.annee_scolaire_id FROM inscription i JOIN annee_scolaire a ON a.annee_scolaire_id = i.annee_scolaire_id
                         WHERE i.eleve_id = echeancier.eleve_id AND i.etablissement_id = echeancier.etablissement_id AND i.est_supprime = 0
                           AND date(echeancier.echeance) BETWEEN date(a.date_debut) AND date(a.date_fin)
                         ORDER BY a.date_debut DESC LIMIT 1),
                        (SELECT a.annee_scolaire_id FROM inscription i JOIN annee_scolaire a ON a.annee_scolaire_id = i.annee_scolaire_id
                         WHERE i.eleve_id = echeancier.eleve_id AND i.etablissement_id = echeancier.etablissement_id AND i.est_supprime = 0
                           AND date(echeancier.date_creation) BETWEEN date(a.date_debut) AND date(a.date_fin)
                         ORDER BY a.date_debut DESC LIMIT 1),
                        (SELECT a.annee_scolaire_id FROM annee_scolaire a
                         WHERE a.etablissement_id = echeancier.etablissement_id
                           AND date('now') BETWEEN date(a.date_debut) AND date(a.date_fin)
                         ORDER BY a.date_debut DESC LIMIT 1),
                        (SELECT a.annee_scolaire_id FROM annee_scolaire a
                         WHERE a.etablissement_id = echeancier.etablissement_id
                         ORDER BY a.date_debut DESC LIMIT 1))
                WHERE annee_scolaire_id IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_echeancier_etablissement_id_annee_scolaire_id",
                table: "echeancier");

            migrationBuilder.DropColumn(
                name: "annee_scolaire_id",
                table: "echeancier");
        }
    }
}
