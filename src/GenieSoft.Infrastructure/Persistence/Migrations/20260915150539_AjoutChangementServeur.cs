using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutChangementServeur : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "changement_serveur",
                columns: table => new
                {
                    changement_serveur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_sequence = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    nom_table = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    enregistrement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_operation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    id_changement_client = table.Column<Guid>(type: "uuid", nullable: false),
                    date_application = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_changement_serveur", x => x.changement_serveur_id);
                    table.ForeignKey(
                        name: "FK_changement_serveur_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_changement_serveur_etablissement_id_id_changement_client",
                table: "changement_serveur",
                columns: new[] { "etablissement_id", "id_changement_client" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_changement_serveur_etablissement_id_numero_sequence",
                table: "changement_serveur",
                columns: new[] { "etablissement_id", "numero_sequence" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "changement_serveur");
        }
    }
}
