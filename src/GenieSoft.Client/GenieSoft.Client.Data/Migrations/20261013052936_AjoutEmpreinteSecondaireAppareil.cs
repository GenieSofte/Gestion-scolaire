using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutEmpreinteSecondaireAppareil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "date_debut_attente_secondaire",
                table: "appareil",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_validation_secondaire",
                table: "appareil",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "empreinte_secondaire",
                table: "appareil",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "statut_secondaire",
                table: "appareil",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "EnAttente");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "date_debut_attente_secondaire",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "date_validation_secondaire",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "empreinte_secondaire",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "statut_secondaire",
                table: "appareil");
        }
    }
}
