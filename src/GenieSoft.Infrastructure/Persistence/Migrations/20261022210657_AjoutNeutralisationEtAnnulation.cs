using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutNeutralisationEtAnnulation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "date_neutralisation",
                table: "note",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_neutralisation",
                table: "note",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "neutralisee",
                table: "note",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "neutralisee_par",
                table: "note",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "annulee",
                table: "evaluation",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "annulee_par",
                table: "evaluation",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_annulation",
                table: "evaluation",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_annulation",
                table: "evaluation",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "date_neutralisation",
                table: "note");

            migrationBuilder.DropColumn(
                name: "motif_neutralisation",
                table: "note");

            migrationBuilder.DropColumn(
                name: "neutralisee",
                table: "note");

            migrationBuilder.DropColumn(
                name: "neutralisee_par",
                table: "note");

            migrationBuilder.DropColumn(
                name: "annulee",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "annulee_par",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "date_annulation",
                table: "evaluation");

            migrationBuilder.DropColumn(
                name: "motif_annulation",
                table: "evaluation");
        }
    }
}
