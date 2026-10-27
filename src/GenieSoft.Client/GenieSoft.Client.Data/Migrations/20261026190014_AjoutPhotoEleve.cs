using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutPhotoEleve : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "photo_eleve",
                columns: table => new
                {
                    photo_eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    contenu = table.Column<byte[]>(type: "BLOB", nullable: false),
                    largeur = table.Column<int>(type: "INTEGER", nullable: false),
                    hauteur = table.Column<int>(type: "INTEGER", nullable: false),
                    empreinte = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    depose_le = table.Column<DateTime>(type: "TEXT", nullable: false),
                    depose_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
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
                    table.PrimaryKey("PK_photo_eleve", x => x.photo_eleve_id);
                    table.ForeignKey(
                        name: "FK_photo_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_photo_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_photo_eleve_utilisateur_depose_par_id",
                        column: x => x.depose_par_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_photo_eleve_depose_par_id",
                table: "photo_eleve",
                column: "depose_par_id");

            migrationBuilder.CreateIndex(
                name: "IX_photo_eleve_eleve_id",
                table: "photo_eleve",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_photo_eleve_etablissement_id_eleve_id",
                table: "photo_eleve",
                columns: new[] { "etablissement_id", "eleve_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "photo_eleve");
        }
    }
}
