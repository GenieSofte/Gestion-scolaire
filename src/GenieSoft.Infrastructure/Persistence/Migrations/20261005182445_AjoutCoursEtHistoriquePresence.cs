using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutCoursEtHistoriquePresence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "matiere_id",
                table: "presence",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "historique_presence",
                columns: table => new
                {
                    historique_presence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    presence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ancien_statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    nouveau_statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ancien_motif_absence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nouveau_motif_absence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ancienne_justification = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    nouvelle_justification = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    modifie_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_action = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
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
                    table.PrimaryKey("PK_historique_presence", x => x.historique_presence_id);
                    table.ForeignKey(
                        name: "FK_historique_presence_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_presence_presence_presence_id",
                        column: x => x.presence_id,
                        principalTable: "presence",
                        principalColumn: "presence_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_presence_utilisateur_modifie_par",
                        column: x => x.modifie_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_presence_matiere_id",
                table: "presence",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_presence_etablissement_id",
                table: "historique_presence",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_presence_modifie_par",
                table: "historique_presence",
                column: "modifie_par");

            migrationBuilder.CreateIndex(
                name: "IX_historique_presence_presence_id_date_action",
                table: "historique_presence",
                columns: new[] { "presence_id", "date_action" });

            migrationBuilder.AddForeignKey(
                name: "FK_presence_matiere_matiere_id",
                table: "presence",
                column: "matiere_id",
                principalTable: "matiere",
                principalColumn: "matiere_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_presence_matiere_matiere_id",
                table: "presence");

            migrationBuilder.DropTable(
                name: "historique_presence");

            migrationBuilder.DropIndex(
                name: "IX_presence_matiere_id",
                table: "presence");

            migrationBuilder.DropColumn(
                name: "matiere_id",
                table: "presence");
        }
    }
}
