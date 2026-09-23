using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// NO-OP INTENTIONNEL — corrigé le 2026-09-23.
    ///
    /// Cette migration avait été générée (commit 36243c8) en comparant le modèle EF actuel
    /// à <see cref="GenieSoftDbContextModelSnapshot"/>, dont le contenu avait été faussé par
    /// une fusion Git antérieure (commit 794d000) : le snapshot texte affichait ces ~40 tables
    /// SANS les colonnes de synchronisation (`est_supprime`, `horodatages_champs`, `supprime_le`,
    /// `supprime_par_id`), alors que la vraie base de données les avait déjà, ajoutées par les
    /// migrations "Generaliser..." d'origine de chaque domaine :
    ///   - GeneraliserSynchronisationElevesVieScolaire (20260916232045) : type_sanction,
    ///     type_incident, type_document, tuteur, sanction, presence, motif_absence, inscription,
    ///     incident_disciplinaire, historique_statut_eleve, historique_scolaire, eleve_tuteur,
    ///     document_eleve, autorisation_sortie, alerte_absence.
    ///   - GeneraliserSynchronisationNotesEvaluations (20260917203423) : type_evaluation,
    ///     synthese_periode_eleve, periode_notation, note, journal_audit_notes, evaluation,
    ///     coefficient_matiere, bareme_notation.
    ///   - GeneraliserSynchronisationFinances (20260918151134) : type_frais,
    ///     synthese_financiere_eleve, recu, periode_frais, paiement, mode_paiement, echeancier.
    ///   - GeneraliserSynchronisationBulletins (20260919112018) : synthese_bulletin,
    ///     ligne_bulletin, gabarit_bulletin, bulletin.
    ///   - GeneraliserSynchronisationEmploiDuTempsDivers (20260919145025) : journal_synchronisation,
    ///     journal_conflit, journal_audit, document_genere, creneau_edt, appareil.
    ///
    /// Les 40 tables ci-dessus ont été vérifiées une par une : chacune a déjà, depuis sa
    /// migration d'origine listée plus haut, exactement les colonnes que cette migration de
    /// rattrapage tentait de réajouter (mêmes noms, mêmes types, mêmes valeurs par défaut).
    /// Appliquer les AddColumn/DropColumn d'origine de ce fichier sur une vraie base à jour
    /// échouait donc avec "column already exists" — révélé par le test de bout en bout de la
    /// Tâche 3 (Stages) du plan hors-ligne, exécuté contre un vrai Postgres via Testcontainers.
    ///
    /// La seule chose qui avait réellement besoin d'être corrigée était le fichier de cache
    /// `GenieSoftDbContextModelSnapshot.cs` (jamais consulté par `dotnet ef database update` —
    /// seulement par l'outillage `migrations add` pour calculer le PROCHAIN diff). Ce fichier,
    /// tel que régénéré par le commit 36243c8, est correct et reste inchangé.
    ///
    /// Cette classe de migration doit rester présente et enregistrée dans
    /// `__EFMigrationsHistory` (elle a déjà été appliquée sur au moins un environnement), mais
    /// son Up()/Down() ne doit plus rien faire sur les colonnes déjà réellement présentes.
    /// Seul l'UpdateData sur `gabarit_bulletin` est conservé : c'est un simple backfill
    /// idempotent qui réécrit les mêmes valeurs de seed déjà déclarées par
    /// GeneraliserSynchronisationBulletins (20260919112018) — sans risque même rejoué.
    /// </summary>
    /// <inheritdoc />
    public partial class RattrapageColonnesSynchronisation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000001"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
