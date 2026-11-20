using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PiecesFournies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "date_fourniture",
                table: "document_eleve",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fourni_par",
                table: "document_eleve",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.InsertData(
                table: "type_document",
                columns: new[] { "type_document_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "nom", "obligatoire", "supprime_le", "supprime_par_id", "systeme" },
                values: new object[] { new Guid("00000000-0000-0000-0009-000000000001"), new DateTime(2026, 11, 20, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", "Certificat de nationalité", true, null, null, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "type_document",
                keyColumn: "type_document_id",
                keyValue: new Guid("00000000-0000-0000-0009-000000000001"));

            migrationBuilder.DropColumn(
                name: "date_fourniture",
                table: "document_eleve");

            migrationBuilder.DropColumn(
                name: "fourni_par",
                table: "document_eleve");
        }
    }
}
