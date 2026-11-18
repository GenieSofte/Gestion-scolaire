using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdministrateurPrincipal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_administrateur_principal",
                table: "utilisateur",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_administrateur_principal",
                table: "utilisateur");
        }
    }
}
