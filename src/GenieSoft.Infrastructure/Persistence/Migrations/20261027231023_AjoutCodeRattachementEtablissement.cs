using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutCodeRattachementEtablissement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "code_rattachement_etablissement",
                columns: table => new
                {
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    cree_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_code_rattachement_etablissement", x => x.etablissement_id);
                    table.ForeignKey(
                        name: "FK_code_rattachement_etablissement_etablissement_etablissement~",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_code_rattachement_etablissement_code",
                table: "code_rattachement_etablissement",
                column: "code",
                unique: true);

            // Le tableau de bord GénieSoft affiche le code sur la fiche de l'école, pour le dicter à qui installe les postes.
            migrationBuilder.Sql("GRANT SELECT ON code_rattachement_etablissement TO dashboard_lecture;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "code_rattachement_etablissement");
        }
    }
}
