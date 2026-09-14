using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreatePhase0 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pays",
                columns: table => new
                {
                    pays_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ministere_education = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ministere_enseignement_professionnel = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    devise = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    langue_officielle = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    organisme_examens = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pays", x => x.pays_id);
                });

            migrationBuilder.CreateTable(
                name: "permission",
                columns: table => new
                {
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    portee = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permission", x => x.permission_id);
                });

            migrationBuilder.CreateTable(
                name: "etablissement",
                columns: table => new
                {
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pays_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    secteur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ville = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    region = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    actif = table.Column<bool>(type: "boolean", nullable: false),
                    logo_url = table.Column<string>(type: "text", nullable: true),
                    telephone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    nom_signataire = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fonction_signataire = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    numero_agrement = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etablissement", x => x.etablissement_id);
                    table.ForeignKey(
                        name: "FK_etablissement_pays_pays_id",
                        column: x => x.pays_id,
                        principalTable: "pays",
                        principalColumn: "pays_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role", x => x.role_id);
                    table.ForeignKey(
                        name: "FK_role_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "utilisateur",
                columns: table => new
                {
                    utilisateur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom_utilisateur = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    mot_de_passe_hash = table.Column<string>(type: "text", nullable: false),
                    nom_complet = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    telephone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    actif = table.Column<bool>(type: "boolean", nullable: false),
                    derniere_connexion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    tentatives_echec = table.Column<int>(type: "integer", nullable: false),
                    verrouille_jusqu_a = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilisateur", x => x.utilisateur_id);
                    table.ForeignKey(
                        name: "FK_utilisateur_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_permission",
                columns: table => new
                {
                    role_permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permission", x => x.role_permission_id);
                    table.ForeignKey(
                        name: "FK_role_permission_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_role_permission_permission_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permission",
                        principalColumn: "permission_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_role_permission_role_role_id",
                        column: x => x.role_id,
                        principalTable: "role",
                        principalColumn: "role_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "journal_audit",
                columns: table => new
                {
                    journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    utilisateur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    type_entite = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    entite_id = table.Column<Guid>(type: "uuid", nullable: true),
                    anciennes_valeurs = table.Column<string>(type: "jsonb", nullable: true),
                    nouvelles_valeurs = table.Column<string>(type: "jsonb", nullable: true),
                    horodatage = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_audit", x => x.journal_id);
                    table.ForeignKey(
                        name: "FK_journal_audit_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_audit_utilisateur_utilisateur_id",
                        column: x => x.utilisateur_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "utilisateur_role",
                columns: table => new
                {
                    utilisateur_role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    utilisateur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_principal = table.Column<bool>(type: "boolean", nullable: false),
                    attribue_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilisateur_role", x => x.utilisateur_role_id);
                    table.ForeignKey(
                        name: "FK_utilisateur_role_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_utilisateur_role_role_role_id",
                        column: x => x.role_id,
                        principalTable: "role",
                        principalColumn: "role_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_utilisateur_role_utilisateur_attribue_par",
                        column: x => x.attribue_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_utilisateur_role_utilisateur_utilisateur_id",
                        column: x => x.utilisateur_id,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "pays",
                columns: new[] { "pays_id", "code", "date_creation", "date_modification", "devise", "langue_officielle", "ministere_education", "ministere_enseignement_professionnel", "nom", "organisme_examens" },
                values: new object[] { new Guid("00000000-0000-0000-0001-000000000001"), "NE", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "XOF", "Français", "Ministère de l'Éducation Nationale", "Ministère de l'Enseignement Professionnel et Technique", "Niger", "OBEECS" });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000001"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "utilisateur", null },
                    { new Guid("00000000-0000-0000-0003-000000000002"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "utilisateur", null },
                    { new Guid("00000000-0000-0000-0003-000000000003"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "utilisateur", null },
                    { new Guid("00000000-0000-0000-0003-000000000004"), "desactiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "utilisateur", null },
                    { new Guid("00000000-0000-0000-0003-000000000005"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "etablissement", null },
                    { new Guid("00000000-0000-0000-0003-000000000006"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "etablissement", null }
                });

            migrationBuilder.InsertData(
                table: "role",
                columns: new[] { "role_id", "code", "date_creation", "date_modification", "description", "etablissement_id", "nom", "systeme" },
                values: new object[] { new Guid("00000000-0000-0000-0002-000000000001"), "ADMINISTRATEUR", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Accès complet à l'établissement", null, "Administrateur", true });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000001"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000001"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000002"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000002"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000003"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000003"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000004"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000004"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000005"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000005"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000006"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000006"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_etablissement_pays_id",
                table: "etablissement",
                column: "pays_id");

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_etablissement_id_horodatage",
                table: "journal_audit",
                columns: new[] { "etablissement_id", "horodatage" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_etablissement_id_type_entite_entite_id",
                table: "journal_audit",
                columns: new[] { "etablissement_id", "type_entite", "entite_id" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_utilisateur_id",
                table: "journal_audit",
                column: "utilisateur_id");

            migrationBuilder.CreateIndex(
                name: "IX_pays_code",
                table: "pays",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_permission_module_action",
                table: "permission",
                columns: new[] { "module", "action" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_etablissement_id",
                table: "role",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_role_permission_etablissement_id",
                table: "role_permission",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_role_permission_permission_id",
                table: "role_permission",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "IX_role_permission_role_id_permission_id",
                table: "role_permission",
                columns: new[] { "role_id", "permission_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateur_etablissement_id_actif",
                table: "utilisateur",
                columns: new[] { "etablissement_id", "actif" });

            migrationBuilder.CreateIndex(
                name: "IX_utilisateur_etablissement_id_nom_utilisateur",
                table: "utilisateur",
                columns: new[] { "etablissement_id", "nom_utilisateur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateur_role_attribue_par",
                table: "utilisateur_role",
                column: "attribue_par");

            migrationBuilder.CreateIndex(
                name: "IX_utilisateur_role_etablissement_id_utilisateur_id",
                table: "utilisateur_role",
                columns: new[] { "etablissement_id", "utilisateur_id" });

            migrationBuilder.CreateIndex(
                name: "IX_utilisateur_role_role_id",
                table: "utilisateur_role",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_utilisateur_role_utilisateur_id_role_id",
                table: "utilisateur_role",
                columns: new[] { "utilisateur_id", "role_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "journal_audit");

            migrationBuilder.DropTable(
                name: "role_permission");

            migrationBuilder.DropTable(
                name: "utilisateur_role");

            migrationBuilder.DropTable(
                name: "permission");

            migrationBuilder.DropTable(
                name: "role");

            migrationBuilder.DropTable(
                name: "utilisateur");

            migrationBuilder.DropTable(
                name: "etablissement");

            migrationBuilder.DropTable(
                name: "pays");
        }
    }
}
