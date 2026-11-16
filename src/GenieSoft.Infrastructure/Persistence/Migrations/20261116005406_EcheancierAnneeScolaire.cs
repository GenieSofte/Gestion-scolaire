using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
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
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_etablissement_id_annee_scolaire_id",
                table: "echeancier",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            // Données (même règle que la migration poste du même nom, RAPPORT.md §153) : chaque échéancier sans année reçoit, dans l'ordre,
            // l'année d'une inscription de l'élève qui couvre son échéance, puis sa date de création ; à défaut l'année active de l'école
            // (celle qui couvre aujourd'hui) ; à défaut la plus récente. Rien n'est supprimé ; rejouable (seules les lignes sans année).
            // Le serveur horodate le champ et l'inscrit au journal de tirage, pour que les postes reçoivent la colonne remplie.
            migrationBuilder.Sql("""
                WITH remplis AS (
                    UPDATE echeancier e
                    SET annee_scolaire_id = coalesce(
                            (SELECT a.annee_scolaire_id FROM inscription i JOIN annee_scolaire a ON a.annee_scolaire_id = i.annee_scolaire_id
                             WHERE i.eleve_id = e.eleve_id AND i.etablissement_id = e.etablissement_id AND NOT i.est_supprime
                               AND e.echeance::date BETWEEN a.date_debut::date AND a.date_fin::date
                             ORDER BY a.date_debut DESC LIMIT 1),
                            (SELECT a.annee_scolaire_id FROM inscription i JOIN annee_scolaire a ON a.annee_scolaire_id = i.annee_scolaire_id
                             WHERE i.eleve_id = e.eleve_id AND i.etablissement_id = e.etablissement_id AND NOT i.est_supprime
                               AND e.date_creation::date BETWEEN a.date_debut::date AND a.date_fin::date
                             ORDER BY a.date_debut DESC LIMIT 1),
                            (SELECT a.annee_scolaire_id FROM annee_scolaire a
                             WHERE a.etablissement_id = e.etablissement_id
                               AND current_date BETWEEN a.date_debut::date AND a.date_fin::date
                             ORDER BY a.date_debut DESC LIMIT 1),
                            (SELECT a.annee_scolaire_id FROM annee_scolaire a
                             WHERE a.etablissement_id = e.etablissement_id
                             ORDER BY a.date_debut DESC LIMIT 1)),
                        horodatages_champs = jsonb_set(coalesce(nullif(e.horodatages_champs, ''), '{}')::jsonb, '{AnneeScolaireId}', '"2026-11-16T00:00:00Z"')::text
                    WHERE e.annee_scolaire_id IS NULL
                      AND EXISTS (SELECT 1 FROM annee_scolaire a WHERE a.etablissement_id = e.etablissement_id)
                    RETURNING e.echeancier_id, e.etablissement_id)
                INSERT INTO changement_serveur (changement_serveur_id, etablissement_id, nom_table, enregistrement_id, type_operation, id_changement_client, date_application)
                SELECT gen_random_uuid(), etablissement_id, 'echeancier', echeancier_id, 'Modification', gen_random_uuid(), now() FROM remplis;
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
