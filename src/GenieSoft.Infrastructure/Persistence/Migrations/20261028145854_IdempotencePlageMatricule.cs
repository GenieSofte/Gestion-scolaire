using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IdempotencePlageMatricule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "demande_id",
                table: "plage_matricule",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Les plages attribuées avant ce correctif reçoivent chacune un identifiant distinct, sinon l'index unique échouerait.
            migrationBuilder.Sql("UPDATE plage_matricule SET demande_id = gen_random_uuid();");

            migrationBuilder.CreateIndex(
                name: "IX_plage_matricule_etablissement_id_demande_id",
                table: "plage_matricule",
                columns: new[] { "etablissement_id", "demande_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_plage_matricule_etablissement_id_demande_id",
                table: "plage_matricule");

            migrationBuilder.DropColumn(
                name: "demande_id",
                table: "plage_matricule");
        }
    }
}
