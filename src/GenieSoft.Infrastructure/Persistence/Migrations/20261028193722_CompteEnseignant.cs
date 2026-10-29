using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CompteEnseignant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "utilisateur_id",
                table: "enseignant",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_utilisateur_id",
                table: "enseignant",
                column: "utilisateur_id",
                unique: true,
                filter: "utilisateur_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_enseignant_utilisateur_id",
                table: "enseignant");

            migrationBuilder.DropColumn(
                name: "utilisateur_id",
                table: "enseignant");
        }
    }
}
