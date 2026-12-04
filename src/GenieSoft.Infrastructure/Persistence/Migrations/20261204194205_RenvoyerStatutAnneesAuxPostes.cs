using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenvoyerStatutAnneesAuxPostes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // StatutAnneeScolaire et UneSeuleAnneeEnCours ont posé le statut en SQL, sans journal : les postes (qui tirent
            // changement_serveur, pas date_modification) gardaient deux années « en cours ». On date le champ et on journalise.
            migrationBuilder.Sql("""
                WITH annees AS (
                    UPDATE annee_scolaire
                    SET horodatages_champs = jsonb_set(coalesce(nullif(horodatages_champs, ''), '{}')::jsonb, '{Statut}',
                                                       to_jsonb(to_char(now() AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')))::text,
                        date_modification = now()
                    WHERE NOT est_supprime
                    RETURNING annee_scolaire_id, etablissement_id)
                INSERT INTO changement_serveur (changement_serveur_id, etablissement_id, nom_table, enregistrement_id, type_operation, id_changement_client, date_application)
                SELECT gen_random_uuid(), etablissement_id, 'anneescolaire', annee_scolaire_id, 'Modification', gen_random_uuid(), now() FROM annees;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rien à défaire : renvoyer un statut juste ne change aucune donnée.
        }
    }
}
