using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutReferentielPaysEtMentionsOfficielles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ministere_enseignement_professionnel",
                table: "pays",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ministere_education",
                table: "pays",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "couleurs_drapeau",
                table: "pays",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "devise_nationale",
                table: "pays",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "intitule_etat",
                table: "pays",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "libelle_direction_regionale",
                table: "pays",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "regions",
                table: "pays",
                type: "character varying(6060)",
                maxLength: 6060,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "couleurs_drapeau",
                table: "etablissement",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "devise_nationale",
                table: "etablissement",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "direction_regionale",
                table: "etablissement",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "intitule_etat",
                table: "etablissement",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "libelle_direction_regionale_pays",
                table: "etablissement",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ministere_general",
                table: "etablissement",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ministere_professionnel",
                table: "etablissement",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "nom_pays",
                table: "etablissement",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "regions_pays",
                table: "etablissement",
                type: "character varying(6060)",
                maxLength: 6060,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "pays",
                keyColumn: "pays_id",
                keyValue: new Guid("00000000-0000-0000-0001-000000000001"),
                columns: new[] { "couleurs_drapeau", "devise_nationale", "intitule_etat", "libelle_direction_regionale", "regions" },
                values: new object[] { "#E05206;#FFFFFF;#0DB02B", "Fraternité – Travail – Progrès", "République du Niger", "D.R.E.S", "Agadez\nDiffa\nDosso\nMaradi\nNiamey\nTahoua\nTillabéri\nZinder" });

            // Établissements déjà créés (RAPPORT.md §127.10) : copie de la fiche de leur pays et mentions officielles préremplies,
            // comme le fait désormais l'amorçage. La migration du poste remplit sa propre ligne à l'identique (même fiche).
            migrationBuilder.Sql(
                """
                UPDATE etablissement AS e
                SET nom_pays = p.nom,
                    couleurs_drapeau = p.couleurs_drapeau,
                    regions_pays = p.regions,
                    libelle_direction_regionale_pays = p.libelle_direction_regionale,
                    intitule_etat = p.intitule_etat,
                    devise_nationale = p.devise_nationale,
                    ministere_general = p.ministere_education,
                    ministere_professionnel = p.ministere_enseignement_professionnel,
                    direction_regionale = CASE
                        WHEN p.libelle_direction_regionale IS NULL OR btrim(p.libelle_direction_regionale) = '' THEN NULL
                        WHEN e.region IS NULL OR btrim(e.region) = '' THEN p.libelle_direction_regionale
                        ELSE p.libelle_direction_regionale || ' / ' || btrim(e.region)
                    END
                FROM pays AS p
                WHERE p.pays_id = e.pays_id;
                """);

            // Le dashboard de contrôle lit le référentiel avec son rôle restreint (lecture seule) ; il écrit par l'API.
            migrationBuilder.Sql("GRANT SELECT ON pays TO dashboard_lecture;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("REVOKE SELECT ON pays FROM dashboard_lecture;");

            migrationBuilder.DropColumn(
                name: "couleurs_drapeau",
                table: "pays");

            migrationBuilder.DropColumn(
                name: "devise_nationale",
                table: "pays");

            migrationBuilder.DropColumn(
                name: "intitule_etat",
                table: "pays");

            migrationBuilder.DropColumn(
                name: "libelle_direction_regionale",
                table: "pays");

            migrationBuilder.DropColumn(
                name: "regions",
                table: "pays");

            migrationBuilder.DropColumn(
                name: "couleurs_drapeau",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "devise_nationale",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "direction_regionale",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "intitule_etat",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "libelle_direction_regionale_pays",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "ministere_general",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "ministere_professionnel",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "nom_pays",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "regions_pays",
                table: "etablissement");

            migrationBuilder.AlterColumn<string>(
                name: "ministere_enseignement_professionnel",
                table: "pays",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ministere_education",
                table: "pays",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);
        }
    }
}
