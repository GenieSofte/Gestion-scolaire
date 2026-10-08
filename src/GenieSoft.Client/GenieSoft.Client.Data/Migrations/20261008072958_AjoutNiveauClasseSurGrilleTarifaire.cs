using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutNiveauClasseSurGrilleTarifaire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_frais_id_secteur_type_enseignement",
                table: "grille_tarifaire");

            migrationBuilder.AddColumn<Guid>(
                name: "niveau_classe_id",
                table: "grille_tarifaire",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_frais_id_secteur_type_enseignement_niveau_classe_id",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "secteur", "type_enseignement", "niveau_classe_id" },
                unique: true,
                filter: "est_supprime = false");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_niveau_classe_id",
                table: "grille_tarifaire",
                column: "niveau_classe_id");

            migrationBuilder.AddForeignKey(
                name: "FK_grille_tarifaire_niveau_classe_niveau_classe_id",
                table: "grille_tarifaire",
                column: "niveau_classe_id",
                principalTable: "niveau_classe",
                principalColumn: "niveau_classe_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_grille_tarifaire_niveau_classe_niveau_classe_id",
                table: "grille_tarifaire");

            migrationBuilder.DropIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_frais_id_secteur_type_enseignement_niveau_classe_id",
                table: "grille_tarifaire");

            migrationBuilder.DropIndex(
                name: "IX_grille_tarifaire_niveau_classe_id",
                table: "grille_tarifaire");

            migrationBuilder.DropColumn(
                name: "niveau_classe_id",
                table: "grille_tarifaire");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_frais_id_secteur_type_enseignement",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "secteur", "type_enseignement" },
                unique: true,
                filter: "est_supprime = false");
        }
    }
}
