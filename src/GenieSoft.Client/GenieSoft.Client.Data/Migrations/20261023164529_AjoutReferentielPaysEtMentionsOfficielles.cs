using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutReferentielPaysEtMentionsOfficielles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CouleursDrapeau",
                table: "Pays",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeviseNationale",
                table: "Pays",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IntituleEtat",
                table: "Pays",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LibelleDirectionRegionale",
                table: "Pays",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Regions",
                table: "Pays",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "couleurs_drapeau",
                table: "etablissement",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "devise_nationale",
                table: "etablissement",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "direction_regionale",
                table: "etablissement",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "intitule_etat",
                table: "etablissement",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "libelle_direction_regionale_pays",
                table: "etablissement",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ministere_general",
                table: "etablissement",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ministere_professionnel",
                table: "etablissement",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "nom_pays",
                table: "etablissement",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "regions_pays",
                table: "etablissement",
                type: "TEXT",
                maxLength: 6060,
                nullable: true);

            // Établissement déjà présent sur ce poste (RAPPORT.md §127.10) : même remplissage que la migration du serveur. Le poste
            // n'a pas le référentiel des pays ; le Niger est le seul pays qui existait avant cette migration, et sa fiche est
            // reprise à l'identique (PaysConfiguration côté serveur). Les modifications suivantes arrivent par synchronisation.
            migrationBuilder.Sql(
                """
                UPDATE etablissement
                SET nom_pays = 'Niger',
                    couleurs_drapeau = '#E05206;#FFFFFF;#0DB02B',
                    regions_pays = 'Agadez' || char(10) || 'Diffa' || char(10) || 'Dosso' || char(10) || 'Maradi' || char(10)
                        || 'Niamey' || char(10) || 'Tahoua' || char(10) || 'Tillabéri' || char(10) || 'Zinder',
                    libelle_direction_regionale_pays = 'D.R.E.S',
                    intitule_etat = 'République du Niger',
                    devise_nationale = 'Fraternité – Travail – Progrès',
                    ministere_general = 'Ministère de l''Éducation Nationale',
                    ministere_professionnel = 'Ministère de l''Enseignement Professionnel et Technique',
                    direction_regionale = CASE
                        WHEN region IS NULL OR trim(region) = '' THEN 'D.R.E.S'
                        ELSE 'D.R.E.S / ' || trim(region)
                    END
                WHERE pays_id = '00000000-0000-0000-0001-000000000001' AND intitule_etat IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CouleursDrapeau",
                table: "Pays");

            migrationBuilder.DropColumn(
                name: "DeviseNationale",
                table: "Pays");

            migrationBuilder.DropColumn(
                name: "IntituleEtat",
                table: "Pays");

            migrationBuilder.DropColumn(
                name: "LibelleDirectionRegionale",
                table: "Pays");

            migrationBuilder.DropColumn(
                name: "Regions",
                table: "Pays");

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
        }
    }
}
