using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutAcceptationConditions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "acceptation_conditions",
                columns: table => new
                {
                    acceptation_conditions_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    utilisateur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    document = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    version = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    acceptee_le = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_acceptation_conditions", x => x.acceptation_conditions_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_acceptation_conditions_utilisateur_id_document_version",
                table: "acceptation_conditions",
                columns: new[] { "utilisateur_id", "document", "version" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "acceptation_conditions");
        }
    }
}
