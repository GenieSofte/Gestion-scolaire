using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutGabaritBulletinIdFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_bulletin_gabarit_bulletin_id",
                table: "bulletin",
                column: "gabarit_bulletin_id");

            migrationBuilder.AddForeignKey(
                name: "FK_bulletin_gabarit_bulletin_gabarit_bulletin_id",
                table: "bulletin",
                column: "gabarit_bulletin_id",
                principalTable: "gabarit_bulletin",
                principalColumn: "gabarit_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_bulletin_gabarit_bulletin_gabarit_bulletin_id",
                table: "bulletin");

            migrationBuilder.DropIndex(
                name: "IX_bulletin_gabarit_bulletin_id",
                table: "bulletin");
        }
    }
}
