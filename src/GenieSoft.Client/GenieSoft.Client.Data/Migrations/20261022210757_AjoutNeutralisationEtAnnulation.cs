using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Client.Data.Migrations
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
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_neutralisation",
                table: "note",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "neutralisee",
                table: "note",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "neutralisee_par",
                table: "note",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "annulee",
                table: "evaluation",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "annulee_par",
                table: "evaluation",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_annulation",
                table: "evaluation",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_annulation",
                table: "evaluation",
                type: "TEXT",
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
