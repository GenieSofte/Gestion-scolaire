using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutConseilDeClasse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appreciation_matiere",
                columns: table => new
                {
                    appreciation_matiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    matiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_id = table.Column<Guid>(type: "uuid", nullable: false),
                    texte = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    auteur_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_appreciation_matiere", x => x.appreciation_matiere_id);
                    table.ForeignKey(
                        name: "FK_appreciation_matiere_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appreciation_matiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appreciation_matiere_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appreciation_matiere_periode_notation_periode_id",
                        column: x => x.periode_id,
                        principalTable: "periode_notation",
                        principalColumn: "periode_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appreciation_matiere_utilisateur_auteur_id",
                        column: x => x.auteur_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "decision_conseil_classe",
                columns: table => new
                {
                    decision_conseil_classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conduite = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    travail = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    distinction = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    decision = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    appreciation_generale = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    motif_ecart = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    auteur_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_decision_conseil_classe", x => x.decision_conseil_classe_id);
                    table.ForeignKey(
                        name: "FK_decision_conseil_classe_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_decision_conseil_classe_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_decision_conseil_classe_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_decision_conseil_classe_periode_notation_periode_id",
                        column: x => x.periode_id,
                        principalTable: "periode_notation",
                        principalColumn: "periode_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_decision_conseil_classe_utilisateur_auteur_id",
                        column: x => x.auteur_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_appreciation_matiere_auteur_id",
                table: "appreciation_matiere",
                column: "auteur_id");

            migrationBuilder.CreateIndex(
                name: "IX_appreciation_matiere_eleve_id",
                table: "appreciation_matiere",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_appreciation_matiere_etablissement_id",
                table: "appreciation_matiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_appreciation_matiere_matiere_id",
                table: "appreciation_matiere",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_appreciation_matiere_periode_id_matiere_id_eleve_id",
                table: "appreciation_matiere",
                columns: new[] { "periode_id", "matiere_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_decision_conseil_classe_auteur_id",
                table: "decision_conseil_classe",
                column: "auteur_id");

            migrationBuilder.CreateIndex(
                name: "IX_decision_conseil_classe_classe_id",
                table: "decision_conseil_classe",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_decision_conseil_classe_eleve_id",
                table: "decision_conseil_classe",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_decision_conseil_classe_etablissement_id",
                table: "decision_conseil_classe",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_decision_conseil_classe_periode_id_classe_id_eleve_id",
                table: "decision_conseil_classe",
                columns: new[] { "periode_id", "classe_id", "eleve_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appreciation_matiere");

            migrationBuilder.DropTable(
                name: "decision_conseil_classe");
        }
    }
}
