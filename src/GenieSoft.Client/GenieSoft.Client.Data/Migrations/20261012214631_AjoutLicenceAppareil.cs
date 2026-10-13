using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjoutLicenceAppareil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "max_appareils",
                table: "etablissement",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_debut_attente",
                table: "appareil",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_validation",
                table: "appareil",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "empreinte_materielle",
                table: "appareil",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "statut_licence",
                table: "appareil",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "EnAttente");

            // Les appareils déjà enregistrés avant ce chantier existaient avant tout mécanisme
            // de licence — traités comme déjà de confiance, jamais bloqués rétroactivement.
            // EmpreinteMaterielle reste NULL : capturée au premier contact suivant, sans
            // déclencher de retour à EnAttente (garde explicite dans Appareil.EnregistrerContact).
            migrationBuilder.Sql(
                """
                UPDATE appareil SET statut_licence = 'Autorise', date_validation = CURRENT_TIMESTAMP
                WHERE statut_licence IS NULL OR statut_licence = 'EnAttente';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "max_appareils",
                table: "etablissement");

            migrationBuilder.DropColumn(
                name: "date_debut_attente",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "date_validation",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "empreinte_materielle",
                table: "appareil");

            migrationBuilder.DropColumn(
                name: "statut_licence",
                table: "appareil");
        }
    }
}
