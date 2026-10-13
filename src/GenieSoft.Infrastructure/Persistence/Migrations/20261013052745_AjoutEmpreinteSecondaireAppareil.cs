using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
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
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_validation_secondaire",
                table: "appareil",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "empreinte_secondaire",
                table: "appareil",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "statut_secondaire",
                table: "appareil",
                type: "character varying(20)",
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
