using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SalairesEnseignants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "enseignant_id",
                table: "depense",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "mois_paye",
                table: "depense",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "nombre_heures",
                table: "depense",
                type: "numeric(6,2)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "remuneration_enseignant",
                columns: table => new
                {
                    remuneration_enseignant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    mode = table.Column<int>(type: "integer", nullable: false),
                    montant = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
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
                    table.PrimaryKey("PK_remuneration_enseignant", x => x.remuneration_enseignant_id);
                    table.ForeignKey(
                        name: "FK_remuneration_enseignant_enseignant_enseignant_id",
                        column: x => x.enseignant_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_remuneration_enseignant_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "categorie_depense",
                columns: new[] { "categorie_depense_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "nom", "supprime_le", "supprime_par_id", "systeme" },
                values: new object[] { new Guid("00000000-0000-0000-0006-000000000001"), new DateTime(2026, 11, 3, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", "Salaires des enseignants", null, null, true });

            migrationBuilder.CreateIndex(
                name: "IX_depense_enseignant_id",
                table: "depense",
                column: "enseignant_id");

            migrationBuilder.CreateIndex(
                name: "IX_depense_etablissement_id_enseignant_id_mois_paye",
                table: "depense",
                columns: new[] { "etablissement_id", "enseignant_id", "mois_paye" });

            migrationBuilder.CreateIndex(
                name: "IX_remuneration_enseignant_enseignant_id",
                table: "remuneration_enseignant",
                column: "enseignant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_remuneration_enseignant_etablissement_id",
                table: "remuneration_enseignant",
                column: "etablissement_id");

            migrationBuilder.AddForeignKey(
                name: "FK_depense_enseignant_enseignant_id",
                table: "depense",
                column: "enseignant_id",
                principalTable: "enseignant",
                principalColumn: "enseignant_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_depense_enseignant_enseignant_id",
                table: "depense");

            migrationBuilder.DropTable(
                name: "remuneration_enseignant");

            migrationBuilder.DropIndex(
                name: "IX_depense_enseignant_id",
                table: "depense");

            migrationBuilder.DropIndex(
                name: "IX_depense_etablissement_id_enseignant_id_mois_paye",
                table: "depense");

            migrationBuilder.DeleteData(
                table: "categorie_depense",
                keyColumn: "categorie_depense_id",
                keyValue: new Guid("00000000-0000-0000-0006-000000000001"));

            migrationBuilder.DropColumn(
                name: "enseignant_id",
                table: "depense");

            migrationBuilder.DropColumn(
                name: "mois_paye",
                table: "depense");

            migrationBuilder.DropColumn(
                name: "nombre_heures",
                table: "depense");
        }
    }
}
