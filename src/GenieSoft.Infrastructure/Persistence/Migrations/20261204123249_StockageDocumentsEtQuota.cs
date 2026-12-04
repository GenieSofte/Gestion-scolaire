using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StockageDocumentsEtQuota : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cle_stockage",
                table: "document_enseignant",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "empreinte",
                table: "document_enseignant",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "taille",
                table: "document_enseignant",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            // Travail 13c : taille et empreinte des documents déjà déposés (le contenu reste en base pour eux).
            migrationBuilder.Sql("UPDATE document_enseignant SET taille = octet_length(contenu), empreinte = encode(sha256(contenu), 'hex');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cle_stockage",
                table: "document_enseignant");

            migrationBuilder.DropColumn(
                name: "empreinte",
                table: "document_enseignant");

            migrationBuilder.DropColumn(
                name: "taille",
                table: "document_enseignant");
        }
    }
}
