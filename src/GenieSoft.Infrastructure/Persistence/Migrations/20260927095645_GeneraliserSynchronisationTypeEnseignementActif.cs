using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationTypeEnseignementActif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "etablissement_type_enseignement_actif",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "etablissement_type_enseignement_actif",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "etablissement_type_enseignement_actif",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "etablissement_type_enseignement_actif",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "etablissement_type_enseignement_actif");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "etablissement_type_enseignement_actif");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "etablissement_type_enseignement_actif");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "etablissement_type_enseignement_actif");
        }
    }
}
