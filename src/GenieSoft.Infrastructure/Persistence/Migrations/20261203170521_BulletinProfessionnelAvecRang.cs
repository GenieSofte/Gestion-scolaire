using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BulletinProfessionnelAvecRang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000003"),
                columns: new[] { "configuration_mise_page", "definition", "nom" },
                values: new object[] { "{\"AfficherMoyenneClasseParMatiere\":true,\"AfficherRangParMatiere\":true,\"AfficherRangGlobal\":true}", "{\"VersionSchema\":1,\"Calcul\":{\"Composantes\":[{\"Code\":\"DEVOIRS\",\"Libelle\":\"Moyenne des devoirs\",\"Categories\":[\"Devoir\",\"Interrogation\",\"Composition\",\"Examen\",\"Pratique\"],\"Poids\":1}],\"MoyenneComposante\":\"Ponderee\",\"ComposanteAbsente\":\"Ignoree\",\"MatiereSansNote\":\"CompteZero\",\"RangGeneral\":true,\"RangParMatiere\":true,\"MoyenneAnnuelle\":\"MoyennePeriodes\",\"PoidsPeriodes\":[],\"Distinctions\":[],\"SeuilDecision\":null,\"LibelleDecisionFavorable\":\"Admis(e)\",\"LibelleDecisionDefavorable\":\"Refus\\u00E9(e)\",\"AutresDecisions\":[]},\"Presentation\":{\"Titre\":\"Bulletin de notes\",\"LignesEntete\":[],\"NotesMultipliees\":false,\"ColonnePoints\":true,\"AppreciationParMatiere\":false,\"EchelleAppreciation\":[],\"ColonneVisa\":false,\"ChoixConduite\":[\"Mauvaise\",\"Assez bonne\",\"Passable\",\"Bonne\"],\"ChoixTravail\":[\"Mauvais\",\"Assez bon\",\"Passable\",\"Bon\"],\"AppreciationGenerale\":true,\"Disposition\":\"Professionnelle\"}}", "Formation professionnelle — moyenne des devoirs et rang" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000003"),
                columns: new[] { "configuration_mise_page", "definition", "nom" },
                values: new object[] { "{\"AfficherMoyenneClasseParMatiere\":false,\"AfficherRangParMatiere\":false,\"AfficherRangGlobal\":false}", "{\"VersionSchema\":1,\"Calcul\":{\"Composantes\":[{\"Code\":\"DEVOIRS\",\"Libelle\":\"Moyenne des devoirs\",\"Categories\":[\"Devoir\",\"Interrogation\",\"Composition\",\"Examen\",\"Pratique\"],\"Poids\":1}],\"MoyenneComposante\":\"Ponderee\",\"ComposanteAbsente\":\"Ignoree\",\"MatiereSansNote\":\"CompteZero\",\"RangGeneral\":false,\"RangParMatiere\":false,\"MoyenneAnnuelle\":\"MoyennePeriodes\",\"PoidsPeriodes\":[],\"Distinctions\":[],\"SeuilDecision\":null,\"LibelleDecisionFavorable\":\"Admis(e)\",\"LibelleDecisionDefavorable\":\"Refus\\u00E9(e)\",\"AutresDecisions\":[]},\"Presentation\":{\"Titre\":\"Bulletin de notes\",\"LignesEntete\":[],\"NotesMultipliees\":false,\"ColonnePoints\":true,\"AppreciationParMatiere\":false,\"EchelleAppreciation\":[],\"ColonneVisa\":false,\"ChoixConduite\":[\"Mauvaise\",\"Assez bonne\",\"Passable\",\"Bonne\"],\"ChoixTravail\":[\"Mauvais\",\"Assez bon\",\"Passable\",\"Bon\"],\"AppreciationGenerale\":true,\"Disposition\":\"Professionnelle\"}}", "Formation professionnelle — moyenne des devoirs, sans rang" });
        }
    }
}
