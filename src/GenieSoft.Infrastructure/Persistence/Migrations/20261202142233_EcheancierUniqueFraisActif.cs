using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EcheancierUniqueFraisActif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Finances, Travail 1a : avant l'index unique, les doublons actifs déjà présents sont regroupés SANS perte d'argent. On garde la
            // ligne au plus petit identifiant, comme le poste (date_creation n'est pas synchronisée), on y rattache les paiements de ses doublons, on archive les doublons, puis on recalcule le payé de
            // toutes les lignes à partir des paiements valides (corrige aussi un solde ancien qui aurait dérivé).
            migrationBuilder.Sql(@"
WITH g AS (
  SELECT echeancier_id,
         ROW_NUMBER() OVER w AS rang,
         FIRST_VALUE(echeancier_id) OVER w AS garde
  FROM echeancier
  WHERE NOT est_supprime
  WINDOW w AS (PARTITION BY etablissement_id, eleve_id, type_frais_id, periode_frais_id, annee_scolaire_id ORDER BY echeancier_id)
)
UPDATE paiement p SET echeancier_id = g.garde FROM g WHERE p.echeancier_id = g.echeancier_id AND g.rang > 1;

WITH g AS (
  SELECT echeancier_id, ROW_NUMBER() OVER (PARTITION BY etablissement_id, eleve_id, type_frais_id, periode_frais_id, annee_scolaire_id
                                           ORDER BY echeancier_id) AS rang
  FROM echeancier WHERE NOT est_supprime
)
UPDATE echeancier e SET est_supprime = TRUE, supprime_le = now() FROM g WHERE e.echeancier_id = g.echeancier_id AND g.rang > 1;

WITH s AS (
  SELECT e.echeancier_id,
         COALESCE((SELECT SUM(p.montant) FROM paiement p LEFT JOIN recu r ON r.recu_id = p.recu_id
                   WHERE p.echeancier_id = e.echeancier_id AND NOT p.est_supprime AND NOT COALESCE(r.annule, FALSE)), 0) AS paye
  FROM echeancier e WHERE NOT e.est_supprime
)
UPDATE echeancier e
SET montant_paye = s.paye,
    solde = GREATEST(0, e.montant_total - e.montant_reduction - s.paye),
    statut = CASE WHEN GREATEST(0, e.montant_total - e.montant_reduction - s.paye) = 0 THEN 'Solde' ELSE 'Actif' END
FROM s
WHERE e.echeancier_id = s.echeancier_id AND e.montant_paye <> s.paye;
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
