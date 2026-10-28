using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutReglesAcademiquesEtMatricules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "matricule_annee",
                table: "etablissement",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "matricule_automatique_verrouille",
                table: "etablissement",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "matricule_chiffres",
                table: "etablissement",
                type: "integer",
                nullable: false,
                defaultValue: 4);

            migrationBuilder.AddColumn<int>(
                name: "matricule_numero_depart",
                table: "etablissement",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "matricule_prefixe",
                table: "etablissement",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "matricule_remise_annuelle",
                table: "etablissement",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // RAPPORT.md §139 : jusqu'ici « automatique » (valeur par défaut) n'attribuait aucun numéro, la saisie restait manuelle.
            // Chaque école repart donc en saisie manuelle et choisit elle-même de passer à l'automatique.
            migrationBuilder.Sql("UPDATE etablissement SET generation_matricule_automatique = false;");

            migrationBuilder.CreateTable(
                name: "plage_matricule",
                columns: table => new
                {
                    plage_matricule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    appareil_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cle = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    debut = table.Column<long>(type: "bigint", nullable: false),
                    fin = table.Column<long>(type: "bigint", nullable: false),
                    attribuee_le = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plage_matricule", x => x.plage_matricule_id);
                    table.ForeignKey(
                        name: "FK_plage_matricule_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[] { new Guid("00000000-0000-0000-0003-000000000169"), "justifier_hors_delai", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "presence", null, null, null });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[] { new Guid("00000000-0000-0000-0004-000000000169"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000169"), new Guid("00000000-0000-0000-0002-000000000001"), null, null });

            migrationBuilder.CreateIndex(
                name: "IX_plage_matricule_etablissement_id_cle_debut",
                table: "plage_matricule",
                columns: new[] { "etablissement_id", "cle", "debut" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "plage_matricule");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000169"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000169"));

            migrationBuilder.DropColumn(
                name: "matricule_annee",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "matricule_automatique_verrouille",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "matricule_chiffres",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "matricule_numero_depart",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "matricule_prefixe",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "matricule_remise_annuelle",
                table: "etablissement");
        }
    }
}
