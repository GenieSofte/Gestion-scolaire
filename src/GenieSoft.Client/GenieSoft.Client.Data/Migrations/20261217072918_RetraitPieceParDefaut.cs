using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <summary>Plus aucune pièce du dossier d'office : le certificat de nationalité (§159) est archivé, pas effacé, car des dossiers
    /// d'élèves peuvent y renvoyer (clé étrangère). Même migration que sur le serveur.</summary>
    public partial class RetraitPieceParDefaut : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE type_document SET est_supprime = 1, supprime_le = strftime('%Y-%m-%d %H:%M:%S', 'now') " +
                "WHERE type_document_id = '00000000-0000-0000-0009-000000000001';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE type_document SET est_supprime = 0, supprime_le = NULL " +
                "WHERE type_document_id = '00000000-0000-0000-0009-000000000001';");
        }
    }
}
