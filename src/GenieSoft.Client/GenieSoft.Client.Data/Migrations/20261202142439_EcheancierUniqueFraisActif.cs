using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class EcheancierUniqueFraisActif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Finances, Travail 1a : on garde la ligne que le serveur connaît (sans création en attente d'envoi), puis la plus petite clé ;
            // date_creation n'est pas synchronisée et ne départage pas. Les paiements déplacés encore en file sont réécrits vers la ligne
            // gardée, et la création en attente d'un doublon archivé est retirée : le serveur l'aurait refusée.
            migrationBuilder.Sql(@"
CREATE TEMP TABLE IF NOT EXISTS doublon_echeancier AS
SELECT echeancier_id,
       ROW_NUMBER() OVER w AS rang,
       FIRST_VALUE(echeancier_id) OVER w AS garde
FROM echeancier
WHERE est_supprime = 0
WINDOW w AS (PARTITION BY etablissement_id, eleve_id, type_frais_id, periode_frais_id, annee_scolaire_id ORDER BY EXISTS (SELECT 1 FROM changement_sortant c WHERE c.EnregistrementId = echeancier.echeancier_id
                                   AND c.NomTable = 'echeancier' AND c.TypeOperation = 'Creation' AND c.EstEnvoye = 0), echeancier_id);

UPDATE changement_sortant
SET ChampsJson = json_set(ChampsJson, '$.EcheancierId', lower((SELECT d.garde FROM doublon_echeancier d JOIN paiement p ON p.echeancier_id = d.echeancier_id
                                                             WHERE p.paiement_id = changement_sortant.EnregistrementId)))
WHERE NomTable = 'paiement' AND EstEnvoye = 0 AND json_valid(ChampsJson) AND json_extract(ChampsJson, '$.EcheancierId') IS NOT NULL
  AND EnregistrementId IN (SELECT p.paiement_id FROM paiement p JOIN doublon_echeancier d ON d.echeancier_id = p.echeancier_id WHERE d.rang > 1);

DELETE FROM changement_sortant
WHERE NomTable = 'echeancier' AND TypeOperation = 'Creation' AND EstEnvoye = 0
  AND EnregistrementId IN (SELECT echeancier_id FROM doublon_echeancier WHERE rang > 1);

UPDATE paiement SET echeancier_id = (SELECT garde FROM doublon_echeancier d WHERE d.echeancier_id = paiement.echeancier_id)
WHERE echeancier_id IN (SELECT echeancier_id FROM doublon_echeancier WHERE rang > 1);

UPDATE echeancier SET est_supprime = 1, supprime_le = strftime('%Y-%m-%d %H:%M:%f', 'now')
WHERE echeancier_id IN (SELECT echeancier_id FROM doublon_echeancier WHERE rang > 1);

UPDATE echeancier
SET montant_paye = CAST(ROUND((SELECT COALESCE(SUM(CAST(p.montant AS REAL)), 0) FROM paiement p LEFT JOIN recu r ON r.recu_id = p.recu_id
                         WHERE p.echeancier_id = echeancier.echeancier_id AND p.est_supprime = 0 AND COALESCE(r.annule, 0) = 0), 2) AS TEXT)
WHERE echeancier_id IN (SELECT garde FROM doublon_echeancier WHERE rang > 1);

UPDATE echeancier
SET solde = CAST(ROUND(MAX(0, CAST(montant_total AS REAL) - CAST(montant_reduction AS REAL) - CAST(montant_paye AS REAL)), 2) AS TEXT),
    statut = CASE WHEN MAX(0, CAST(montant_total AS REAL) - CAST(montant_reduction AS REAL) - CAST(montant_paye AS REAL)) = 0 THEN 'Solde' ELSE 'Actif' END
WHERE echeancier_id IN (SELECT garde FROM doublon_echeancier WHERE rang > 1);

DROP TABLE doublon_echeancier;
");

            migrationBuilder.CreateIndex(
                name: "ux_echeancier_frais_actif",
                table: "echeancier",
                columns: new[] { "etablissement_id", "eleve_id", "type_frais_id", "periode_frais_id", "annee_scolaire_id" },
                unique: true,
                filter: "est_supprime = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_echeancier_frais_actif",
                table: "echeancier");
        }
    }
}
