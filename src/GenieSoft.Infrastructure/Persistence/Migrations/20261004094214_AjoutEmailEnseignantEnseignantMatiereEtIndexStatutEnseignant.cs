using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutEmailEnseignantEnseignantMatiereEtIndexStatutEnseignant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_statut_enseignant_etablissement_id",
                table: "statut_enseignant");

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "enseignant",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "enseignant_matiere",
                columns: table => new
                {
                    enseignant_matiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    matiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    est_supprime = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "uuid", nullable: true),
                    horodatages_champs = table.Column<string>(type: "text", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_enseignant_matiere", x => x.enseignant_matiere_id);
                    table.ForeignKey(
                        name: "FK_enseignant_matiere_enseignant_enseignant_id",
                        column: x => x.enseignant_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_enseignant_matiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_enseignant_matiere_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_statut_enseignant_etablissement_id_code",
                table: "statut_enseignant",
                columns: new[] { "etablissement_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_matiere_enseignant_id_matiere_id",
                table: "enseignant_matiere",
                columns: new[] { "enseignant_id", "matiere_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_matiere_etablissement_id",
                table: "enseignant_matiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_matiere_matiere_id",
                table: "enseignant_matiere",
                column: "matiere_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "enseignant_matiere");

            migrationBuilder.DropIndex(
                name: "IX_statut_enseignant_etablissement_id_code",
                table: "statut_enseignant");

            migrationBuilder.DropColumn(
                name: "email",
                table: "enseignant");

            migrationBuilder.CreateIndex(
                name: "IX_statut_enseignant_etablissement_id",
                table: "statut_enseignant",
                column: "etablissement_id");
        }
    }
}
