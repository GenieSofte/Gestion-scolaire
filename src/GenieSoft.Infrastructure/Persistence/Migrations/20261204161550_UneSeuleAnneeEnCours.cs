using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UneSeuleAnneeEnCours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Travail 17b : la migration StatutAnneeScolaire avait mis TOUTES les années « EnCours ». Par école, on garde en cours
            // celle qui contient aujourd'hui (sinon la plus récente) ; les plus anciennes sont clôturées, les plus récentes en
            // préparation. date_modification avance pour que les postes reçoivent la correction.
            migrationBuilder.Sql("""
                WITH gardee AS (
                    SELECT DISTINCT ON (etablissement_id) etablissement_id, annee_scolaire_id, date_debut
                    FROM annee_scolaire
                    WHERE statut = 'EnCours' AND NOT est_supprime
                    ORDER BY etablissement_id,
                             (now() BETWEEN date_debut AND date_fin) DESC,
                             date_debut DESC
                )
                UPDATE annee_scolaire a
                SET statut = CASE WHEN a.date_debut > g.date_debut THEN 'EnPreparation' ELSE 'Cloturee' END,
                    date_modification = now()
                FROM gardee g
                WHERE a.etablissement_id = g.etablissement_id
                  AND a.annee_scolaire_id <> g.annee_scolaire_id
                  AND a.statut = 'EnCours' AND NOT a.est_supprime;
                """);
            // Garde-fou serveur seulement (le poste reçoit les changements dans un ordre libre) : jamais deux années en cours.
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX ux_annee_scolaire_une_en_cours ON annee_scolaire (etablissement_id)
                WHERE statut = 'EnCours' AND NOT est_supprime;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Les statuts corrigés ne sont pas remis : ils étaient faux.
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_annee_scolaire_une_en_cours;");
        }
    }
}
