using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutGabaritBulletinIdEtGabaritsSystemeBulletin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "gabarit_bulletin_id",
                table: "bulletin",
                type: "uuid",
                nullable: true);

            migrationBuilder.InsertData(
                table: "gabarit_bulletin",
                columns: new[] { "gabarit_id", "configuration_mise_page", "date_creation", "date_modification", "entete_html", "etablissement_id", "horodatages_champs", "nom", "par_defaut", "pied_page_html", "supprime_le", "supprime_par_id", "systeme", "validation_avant_publication" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0005-000000000002"), "{\"AfficherMoyenneClasseParMatiere\":true,\"AfficherRangParMatiere\":true,\"AfficherRangGlobal\":true}", new DateTime(2026, 10, 19, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "{}", "Général (avec rang)", false, null, null, null, true, false },
                    { new Guid("00000000-0000-0000-0005-000000000003"), "{\"AfficherMoyenneClasseParMatiere\":false,\"AfficherRangParMatiere\":false,\"AfficherRangGlobal\":false}", new DateTime(2026, 10, 19, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "{}", "Professionnel (sans rang)", false, null, null, null, true, false }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000002"));

            migrationBuilder.DeleteData(
                table: "gabarit_bulletin",
                keyColumn: "gabarit_id",
                keyValue: new Guid("00000000-0000-0000-0005-000000000003"));

            migrationBuilder.DropColumn(
                name: "gabarit_bulletin_id",
                table: "bulletin");
        }
    }
}
