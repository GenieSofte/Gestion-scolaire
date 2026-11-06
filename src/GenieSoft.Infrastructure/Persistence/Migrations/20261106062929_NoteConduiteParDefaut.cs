using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NoteConduiteParDefaut : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "note_conduite_par_defaut",
                table: "etablissement",
                type: "numeric(4,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_conduite",
                table: "decision_conseil_classe",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "note_conduite",
                table: "decision_conseil_classe",
                type: "numeric(4,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "note_conduite_par_defaut",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "motif_conduite",
                table: "decision_conseil_classe");

            migrationBuilder.DropColumn(
                name: "note_conduite",
                table: "decision_conseil_classe");
        }
    }
}
