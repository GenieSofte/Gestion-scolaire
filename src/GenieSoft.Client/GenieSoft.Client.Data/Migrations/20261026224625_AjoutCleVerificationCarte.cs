using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutCleVerificationCarte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cle_verification_carte",
                table: "etablissement",
                type: "TEXT",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cle_verification_carte",
                table: "etablissement");
        }
    }
}
