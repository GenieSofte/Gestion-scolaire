using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutModelesBulletinEtCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "categorie",
                table: "type_evaluation",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Autre");

            migrationBuilder.AddColumn<Guid>(
                name: "modele_bulletin_id",
                table: "niveau_classe",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "groupe_bulletin",
                table: "matiere",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "nature",
                table: "matiere",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Normale");

            migrationBuilder.AddColumn<int>(
                name: "ordre_bulletin",
                table: "matiere",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "archive",
                table: "gabarit_bulletin",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "definition",
                table: "gabarit_bulletin",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "famille_id",
                table: "gabarit_bulletin",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "gabarit_bulletin",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            // Les types d'évaluation existants reçoivent la catégorie que le moteur leur déduisait jusqu'ici (ClassementProvisoire,
            // RAPPORT.md §116) : d'abord par le code, puis par le libellé, sinon « Devoir ». Aucune note ne change donc de composante.
            migrationBuilder.Sql(
                """
                UPDATE type_evaluation SET categorie = CASE
                    WHEN UPPER(code) LIKE 'COMP%' THEN 'Composition'
                    WHEN UPPER(code) LIKE 'EXA%' THEN 'Examen'
                    WHEN UPPER(code) LIKE 'DEV%' OR UPPER(code) = 'CC' THEN 'Devoir'
                    WHEN UPPER(code) LIKE 'INT%' THEN 'Interrogation'
                    WHEN UPPER(code) = 'TP' OR UPPER(code) LIKE 'PRAT%' THEN 'Pratique'
                    WHEN UPPER(REPLACE(libelle, ' ', '')) LIKE 'COMP%' THEN 'Composition'
                    WHEN UPPER(REPLACE(libelle, ' ', '')) LIKE 'EXA%' THEN 'Examen'
                    WHEN UPPER(REPLACE(libelle, ' ', '')) LIKE 'DEV%' OR UPPER(REPLACE(libelle, ' ', '')) = 'CC' THEN 'Devoir'
                    WHEN UPPER(REPLACE(libelle, ' ', '')) LIKE 'INT%' THEN 'Interrogation'
                    WHEN UPPER(REPLACE(libelle, ' ', '')) = 'TP' OR UPPER(REPLACE(libelle, ' ', '')) LIKE 'PRAT%' THEN 'Pratique'
                    ELSE 'Devoir' END
                """);

            // Nature et place des matières existantes, comme le bulletin les rangeait jusqu'ici : matières ordinaires par ordre
            // alphabétique (ordre 0 : le nom départage), puis l'EPS, puis la conduite. L'école les ajuste dans Paramètres.
            migrationBuilder.Sql("UPDATE matiere SET nature = 'Conduite', ordre_bulletin = 2000 WHERE UPPER(nom) = 'CONDUITE'");
            migrationBuilder.Sql(
                "UPDATE matiere SET nature = 'Eps', ordre_bulletin = 1000 "
                + "WHERE UPPER(REPLACE(nom, ' ', '')) = 'EPS' OR LOWER(nom) LIKE '_ducation physique%'");

            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000001"),
                columns: new[] { "definition", "famille_id", "version" },
                values: new object[] { "{\"VersionSchema\":1,\"Calcul\":{\"Composantes\":[{\"Code\":\"CLASSE\",\"Libelle\":\"Notes de classe\",\"Categories\":[\"Devoir\",\"Interrogation\",\"Pratique\"],\"Poids\":1},{\"Code\":\"COMPO\",\"Libelle\":\"Composition\",\"Categories\":[\"Composition\",\"Examen\"],\"Poids\":1}],\"MoyenneComposante\":\"Ponderee\",\"ComposanteAbsente\":\"Ignoree\",\"MatiereSansNote\":\"NonClasse\",\"RangGeneral\":true,\"RangParMatiere\":true,\"MoyenneAnnuelle\":\"MoyennePeriodes\",\"PoidsPeriodes\":[],\"Distinctions\":[{\"Libelle\":\"Tableau d\\u0027honneur\",\"Seuil\":12,\"ConduiteMinimale\":null},{\"Libelle\":\"Encouragements\",\"Seuil\":14,\"ConduiteMinimale\":null},{\"Libelle\":\"F\\u00E9licitations\",\"Seuil\":16,\"ConduiteMinimale\":null}],\"SeuilDecision\":null,\"LibelleDecisionFavorable\":\"Passe\",\"LibelleDecisionDefavorable\":\"Redouble\",\"AutresDecisions\":[\"Exclu\"]},\"Presentation\":{\"Titre\":\"Bulletin semestriel\",\"LignesEntete\":[],\"NotesMultipliees\":true,\"ColonnePoints\":false,\"AppreciationParMatiere\":true,\"EchelleAppreciation\":[{\"Seuil\":0,\"Libelle\":\"Tr\\u00E8s insuffisant\"},{\"Seuil\":8,\"Libelle\":\"Faible\"},{\"Seuil\":10,\"Libelle\":\"Passable\"},{\"Seuil\":12,\"Libelle\":\"Assez bien\"},{\"Seuil\":14,\"Libelle\":\"Bien\"},{\"Seuil\":16,\"Libelle\":\"Tr\\u00E8s bien\"}],\"ColonneVisa\":true,\"ChoixConduite\":[\"Bien\",\"Passable\",\"Mal\",\"Avertissement\",\"Bl\\u00E2me\"],\"ChoixTravail\":[\"Avertissement\",\"Bl\\u00E2me\"],\"AppreciationGenerale\":true,\"Disposition\":\"CollegeLycee\"}}", new Guid("00000000-0000-0000-0005-000000000001"), 1 });

            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000002"),
                columns: new[] { "definition", "famille_id", "nom", "version" },
                values: new object[] { "{\"VersionSchema\":1,\"Calcul\":{\"Composantes\":[{\"Code\":\"CLASSE\",\"Libelle\":\"Notes de classe\",\"Categories\":[\"Devoir\",\"Interrogation\",\"Pratique\"],\"Poids\":1},{\"Code\":\"COMPO\",\"Libelle\":\"Composition\",\"Categories\":[\"Composition\",\"Examen\"],\"Poids\":1}],\"MoyenneComposante\":\"Ponderee\",\"ComposanteAbsente\":\"Ignoree\",\"MatiereSansNote\":\"NonClasse\",\"RangGeneral\":true,\"RangParMatiere\":true,\"MoyenneAnnuelle\":\"MoyennePeriodes\",\"PoidsPeriodes\":[],\"Distinctions\":[{\"Libelle\":\"Tableau d\\u0027honneur\",\"Seuil\":12,\"ConduiteMinimale\":null},{\"Libelle\":\"Encouragements\",\"Seuil\":14,\"ConduiteMinimale\":null},{\"Libelle\":\"F\\u00E9licitations\",\"Seuil\":16,\"ConduiteMinimale\":null}],\"SeuilDecision\":null,\"LibelleDecisionFavorable\":\"Passe\",\"LibelleDecisionDefavorable\":\"Redouble\",\"AutresDecisions\":[\"Exclu\"]},\"Presentation\":{\"Titre\":\"Bulletin semestriel\",\"LignesEntete\":[],\"NotesMultipliees\":true,\"ColonnePoints\":false,\"AppreciationParMatiere\":true,\"EchelleAppreciation\":[{\"Seuil\":0,\"Libelle\":\"Tr\\u00E8s insuffisant\"},{\"Seuil\":8,\"Libelle\":\"Faible\"},{\"Seuil\":10,\"Libelle\":\"Passable\"},{\"Seuil\":12,\"Libelle\":\"Assez bien\"},{\"Seuil\":14,\"Libelle\":\"Bien\"},{\"Seuil\":16,\"Libelle\":\"Tr\\u00E8s bien\"}],\"ColonneVisa\":true,\"ChoixConduite\":[\"Bien\",\"Passable\",\"Mal\",\"Avertissement\",\"Bl\\u00E2me\"],\"ChoixTravail\":[\"Avertissement\",\"Bl\\u00E2me\"],\"AppreciationGenerale\":true,\"Disposition\":\"CollegeLycee\"}}", new Guid("00000000-0000-0000-0005-000000000002"), "Collège / lycée — composition et rang", 1 });

            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000003"),
                columns: new[] { "definition", "famille_id", "nom", "version" },
                values: new object[] { "{\"VersionSchema\":1,\"Calcul\":{\"Composantes\":[{\"Code\":\"DEVOIRS\",\"Libelle\":\"Moyenne des devoirs\",\"Categories\":[\"Devoir\",\"Interrogation\",\"Composition\",\"Examen\",\"Pratique\"],\"Poids\":1}],\"MoyenneComposante\":\"Ponderee\",\"ComposanteAbsente\":\"Ignoree\",\"MatiereSansNote\":\"CompteZero\",\"RangGeneral\":false,\"RangParMatiere\":false,\"MoyenneAnnuelle\":\"MoyennePeriodes\",\"PoidsPeriodes\":[],\"Distinctions\":[],\"SeuilDecision\":null,\"LibelleDecisionFavorable\":\"Admis(e)\",\"LibelleDecisionDefavorable\":\"Refus\\u00E9(e)\",\"AutresDecisions\":[]},\"Presentation\":{\"Titre\":\"Bulletin de notes\",\"LignesEntete\":[],\"NotesMultipliees\":false,\"ColonnePoints\":true,\"AppreciationParMatiere\":false,\"EchelleAppreciation\":[],\"ColonneVisa\":false,\"ChoixConduite\":[\"Mauvaise\",\"Assez bonne\",\"Passable\",\"Bonne\"],\"ChoixTravail\":[\"Mauvais\",\"Assez bon\",\"Passable\",\"Bon\"],\"AppreciationGenerale\":true,\"Disposition\":\"Professionnelle\"}}", new Guid("00000000-0000-0000-0005-000000000003"), "Formation professionnelle — moyenne des devoirs, sans rang", 1 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "categorie",
                table: "type_evaluation");

            migrationBuilder.DropColumn(
                name: "modele_bulletin_id",
                table: "niveau_classe");

            migrationBuilder.DropColumn(
                name: "groupe_bulletin",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "nature",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "ordre_bulletin",
                table: "matiere");

            migrationBuilder.DropColumn(
                name: "archive",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "definition",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "famille_id",
                table: "gabarit_bulletin");

            migrationBuilder.DropColumn(
                name: "version",
                table: "gabarit_bulletin");

            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000002"),
                column: "nom",
                value: "Général (avec rang)");

            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000003"),
                column: "nom",
                value: "Professionnel (sans rang)");
        }
    }
}
