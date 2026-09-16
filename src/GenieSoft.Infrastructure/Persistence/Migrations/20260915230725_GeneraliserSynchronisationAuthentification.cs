using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneraliserSynchronisationAuthentification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "utilisateur_role",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "utilisateur_role",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "utilisateur_role",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "utilisateur_role",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "utilisateur",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "utilisateur",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "utilisateur",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "utilisateur",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "role_permission",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "role_permission",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "role_permission",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "role_permission",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "role",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "role",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "role",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "role",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_supprime",
                table: "permission",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "horodatages_champs",
                table: "permission",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "supprime_le",
                table: "permission",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "supprime_par_id",
                table: "permission",
                type: "uuid",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000001"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000002"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000003"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000004"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000005"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000006"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000007"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000008"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000009"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000010"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000011"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000012"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000013"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000014"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000015"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000016"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000017"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000018"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000019"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000020"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000021"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000022"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000023"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000024"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000025"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000026"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000027"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000028"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000029"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000030"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000031"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000032"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000033"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000034"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000035"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000036"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000037"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000038"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000039"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000040"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000041"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000042"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000043"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000044"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000045"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000046"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000047"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000048"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000049"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000050"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000051"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000052"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000053"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000054"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000055"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000056"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000057"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000058"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000059"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000060"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000061"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000062"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000063"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000064"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000065"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000066"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000067"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000068"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000069"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000070"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000071"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000072"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000073"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000074"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000075"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000076"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000077"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000078"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000079"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000080"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000081"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000082"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000083"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000084"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000085"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000086"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000087"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000088"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000089"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000090"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000091"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000092"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000093"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000094"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000095"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000096"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000097"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000098"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000099"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000100"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000101"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000102"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000103"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000104"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000105"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000106"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000107"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000108"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000109"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000110"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000111"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000112"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000113"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000114"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000115"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role",
                keyColumn: "role_id",
                keyValue: new Guid("00000000-0000-0000-0002-000000000001"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000001"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000002"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000003"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000004"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000005"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000006"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000007"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000008"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000009"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000010"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000011"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000012"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000013"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000014"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000015"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000016"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000017"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000018"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000019"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000020"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000021"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000022"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000023"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000024"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000025"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000026"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000027"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000028"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000029"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000030"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000031"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000032"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000033"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000034"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000035"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000036"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000037"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000038"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000039"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000040"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000041"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000042"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000043"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000044"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000045"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000046"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000047"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000048"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000049"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000050"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000051"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000052"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000053"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000054"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000055"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000056"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000057"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000058"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000059"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000060"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000061"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000062"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000063"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000064"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000065"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000066"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000067"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000068"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000069"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000070"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000071"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000072"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000073"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000074"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000075"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000076"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000077"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000078"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000079"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000080"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000081"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000082"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000083"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000084"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000085"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000086"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000087"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000088"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000089"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000090"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000091"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000092"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000093"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000094"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000095"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000096"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000097"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000098"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000099"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000100"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000101"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000102"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000103"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000104"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000105"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000106"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000107"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000108"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000109"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000110"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000111"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000112"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000113"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000114"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });

            migrationBuilder.UpdateData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000115"),
                columns: new[] { "horodatages_champs", "supprime_le", "supprime_par_id" },
                values: new object[] { "{}", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "utilisateur_role");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "utilisateur_role");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "utilisateur_role");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "utilisateur_role");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "utilisateur");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "utilisateur");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "utilisateur");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "utilisateur");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "role_permission");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "role_permission");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "role_permission");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "role_permission");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "role");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "role");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "role");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "role");

            migrationBuilder.DropColumn(
                name: "est_supprime",
                table: "permission");

            migrationBuilder.DropColumn(
                name: "horodatages_champs",
                table: "permission");

            migrationBuilder.DropColumn(
                name: "supprime_le",
                table: "permission");

            migrationBuilder.DropColumn(
                name: "supprime_par_id",
                table: "permission");
        }
    }
}
