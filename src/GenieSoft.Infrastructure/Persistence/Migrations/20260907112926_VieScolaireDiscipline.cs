using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VieScolaireDiscipline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "alerte_absence",
                columns: table => new
                {
                    alerte_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_alerte = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    seuil_atteint = table.Column<int>(type: "integer", nullable: true),
                    message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alerte_absence", x => x.alerte_id);
                    table.ForeignKey(
                        name: "FK_alerte_absence_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_alerte_absence_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "autorisation_sortie",
                columns: table => new
                {
                    autorisation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    heure_debut = table.Column<TimeSpan>(type: "time", nullable: true),
                    heure_fin = table.Column<TimeSpan>(type: "time", nullable: true),
                    motif = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    nom_personne_autorisee = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    telephone_personne_autorisee = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    consentement_parent_papier = table.Column<bool>(type: "boolean", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    enregistre_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_autorisation_sortie", x => x.autorisation_id);
                    table.ForeignKey(
                        name: "FK_autorisation_sortie_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_autorisation_sortie_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_autorisation_sortie_utilisateur_enregistre_par",
                        column: x => x.enregistre_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "motif_absence",
                columns: table => new
                {
                    motif_absence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_motif_absence", x => x.motif_absence_id);
                    table.ForeignKey(
                        name: "FK_motif_absence_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "synthese_periode_eleve",
                columns: table => new
                {
                    synthese_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    moyennes_matieres = table.Column<string>(type: "jsonb", nullable: true),
                    moyenne_generale = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    rang = table.Column<int>(type: "integer", nullable: true),
                    effectif_classe = table.Column<int>(type: "integer", nullable: true),
                    validee = table.Column<bool>(type: "boolean", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_synthese_periode_eleve", x => x.synthese_id);
                    table.ForeignKey(
                        name: "FK_synthese_periode_eleve_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_periode_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_periode_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_periode_eleve_periode_notation_periode_id",
                        column: x => x.periode_id,
                        principalTable: "periode_notation",
                        principalColumn: "periode_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_incident",
                columns: table => new
                {
                    type_incident_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_incident", x => x.type_incident_id);
                    table.ForeignKey(
                        name: "FK_type_incident_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_sanction",
                columns: table => new
                {
                    type_sanction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_sanction", x => x.type_sanction_id);
                    table.ForeignKey(
                        name: "FK_type_sanction_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "presence",
                columns: table => new
                {
                    presence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motif_absence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    justification_statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    enregistre_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_presence", x => x.presence_id);
                    table.ForeignKey(
                        name: "FK_presence_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_presence_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_presence_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_presence_motif_absence_motif_absence_id",
                        column: x => x.motif_absence_id,
                        principalTable: "motif_absence",
                        principalColumn: "motif_absence_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_presence_utilisateur_enregistre_par",
                        column: x => x.enregistre_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "incident_disciplinaire",
                columns: table => new
                {
                    incident_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    lieu = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    type_incident_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gravite = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    statut = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_incident_disciplinaire", x => x.incident_id);
                    table.ForeignKey(
                        name: "FK_incident_disciplinaire_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incident_disciplinaire_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incident_disciplinaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_incident_disciplinaire_type_incident_type_incident_id",
                        column: x => x.type_incident_id,
                        principalTable: "type_incident",
                        principalColumn: "type_incident_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sanction",
                columns: table => new
                {
                    sanction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    incident_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_sanction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_debut = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    date_fin = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motif_annulation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    decide_par = table.Column<Guid>(type: "uuid", nullable: true),
                    valide_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sanction", x => x.sanction_id);
                    table.ForeignKey(
                        name: "FK_sanction_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sanction_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sanction_incident_disciplinaire_incident_id",
                        column: x => x.incident_id,
                        principalTable: "incident_disciplinaire",
                        principalColumn: "incident_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sanction_type_sanction_type_sanction_id",
                        column: x => x.type_sanction_id,
                        principalTable: "type_sanction",
                        principalColumn: "type_sanction_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sanction_utilisateur_decide_par",
                        column: x => x.decide_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_sanction_utilisateur_valide_par",
                        column: x => x.valide_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000060"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "motif_absence", null },
                    { new Guid("00000000-0000-0000-0003-000000000061"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "motif_absence", null },
                    { new Guid("00000000-0000-0000-0003-000000000062"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "presence", null },
                    { new Guid("00000000-0000-0000-0003-000000000063"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "presence", null },
                    { new Guid("00000000-0000-0000-0003-000000000064"), "justifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "presence", null },
                    { new Guid("00000000-0000-0000-0003-000000000065"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "autorisation_sortie", null },
                    { new Guid("00000000-0000-0000-0003-000000000066"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "autorisation_sortie", null },
                    { new Guid("00000000-0000-0000-0003-000000000067"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "autorisation_sortie", null },
                    { new Guid("00000000-0000-0000-0003-000000000068"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "alerte_absence", null },
                    { new Guid("00000000-0000-0000-0003-000000000069"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "alerte_absence", null },
                    { new Guid("00000000-0000-0000-0003-000000000070"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "alerte_absence", null },
                    { new Guid("00000000-0000-0000-0003-000000000071"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_incident", null },
                    { new Guid("00000000-0000-0000-0003-000000000072"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_incident", null },
                    { new Guid("00000000-0000-0000-0003-000000000073"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "incident_disciplinaire", null },
                    { new Guid("00000000-0000-0000-0003-000000000074"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "incident_disciplinaire", null },
                    { new Guid("00000000-0000-0000-0003-000000000075"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "incident_disciplinaire", null },
                    { new Guid("00000000-0000-0000-0003-000000000076"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_sanction", null },
                    { new Guid("00000000-0000-0000-0003-000000000077"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_sanction", null },
                    { new Guid("00000000-0000-0000-0003-000000000078"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "sanction", null },
                    { new Guid("00000000-0000-0000-0003-000000000079"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "sanction", null },
                    { new Guid("00000000-0000-0000-0003-000000000080"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "sanction", null },
                    { new Guid("00000000-0000-0000-0003-000000000081"), "generer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "synthese_periode", null },
                    { new Guid("00000000-0000-0000-0003-000000000082"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "synthese_periode", null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000060"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000060"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000061"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000061"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000062"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000062"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000063"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000063"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000064"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000064"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000065"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000065"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000066"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000066"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000067"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000067"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000068"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000068"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000069"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000069"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000070"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000070"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000071"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000071"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000072"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000072"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000073"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000073"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000074"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000074"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000075"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000075"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000076"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000076"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000077"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000077"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000078"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000078"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000079"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000079"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000080"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000080"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000081"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000081"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000082"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000082"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_alerte_absence_eleve_id",
                table: "alerte_absence",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_alerte_absence_etablissement_id_statut",
                table: "alerte_absence",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_autorisation_sortie_eleve_id",
                table: "autorisation_sortie",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_autorisation_sortie_enregistre_par",
                table: "autorisation_sortie",
                column: "enregistre_par");

            migrationBuilder.CreateIndex(
                name: "IX_autorisation_sortie_etablissement_id_eleve_id_date",
                table: "autorisation_sortie",
                columns: new[] { "etablissement_id", "eleve_id", "date" });

            migrationBuilder.CreateIndex(
                name: "IX_incident_disciplinaire_classe_id",
                table: "incident_disciplinaire",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_incident_disciplinaire_eleve_id",
                table: "incident_disciplinaire",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_incident_disciplinaire_etablissement_id_eleve_id",
                table: "incident_disciplinaire",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_incident_disciplinaire_etablissement_id_statut",
                table: "incident_disciplinaire",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_incident_disciplinaire_type_incident_id",
                table: "incident_disciplinaire",
                column: "type_incident_id");

            migrationBuilder.CreateIndex(
                name: "IX_motif_absence_etablissement_id",
                table: "motif_absence",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_presence_classe_id",
                table: "presence",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_presence_eleve_id_date",
                table: "presence",
                columns: new[] { "eleve_id", "date" });

            migrationBuilder.CreateIndex(
                name: "IX_presence_enregistre_par",
                table: "presence",
                column: "enregistre_par");

            migrationBuilder.CreateIndex(
                name: "IX_presence_etablissement_id_classe_id_date",
                table: "presence",
                columns: new[] { "etablissement_id", "classe_id", "date" });

            migrationBuilder.CreateIndex(
                name: "IX_presence_motif_absence_id",
                table: "presence",
                column: "motif_absence_id");

            migrationBuilder.CreateIndex(
                name: "IX_sanction_decide_par",
                table: "sanction",
                column: "decide_par");

            migrationBuilder.CreateIndex(
                name: "IX_sanction_eleve_id",
                table: "sanction",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_sanction_etablissement_id_eleve_id",
                table: "sanction",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sanction_incident_id",
                table: "sanction",
                column: "incident_id");

            migrationBuilder.CreateIndex(
                name: "IX_sanction_type_sanction_id",
                table: "sanction",
                column: "type_sanction_id");

            migrationBuilder.CreateIndex(
                name: "IX_sanction_valide_par",
                table: "sanction",
                column: "valide_par");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_periode_eleve_classe_id",
                table: "synthese_periode_eleve",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_periode_eleve_eleve_id",
                table: "synthese_periode_eleve",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_periode_eleve_etablissement_id_classe_id_periode_id",
                table: "synthese_periode_eleve",
                columns: new[] { "etablissement_id", "classe_id", "periode_id" });

            migrationBuilder.CreateIndex(
                name: "IX_synthese_periode_eleve_periode_id",
                table: "synthese_periode_eleve",
                column: "periode_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_incident_etablissement_id",
                table: "type_incident",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_sanction_etablissement_id",
                table: "type_sanction",
                column: "etablissement_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alerte_absence");

            migrationBuilder.DropTable(
                name: "autorisation_sortie");

            migrationBuilder.DropTable(
                name: "presence");

            migrationBuilder.DropTable(
                name: "sanction");

            migrationBuilder.DropTable(
                name: "synthese_periode_eleve");

            migrationBuilder.DropTable(
                name: "motif_absence");

            migrationBuilder.DropTable(
                name: "incident_disciplinaire");

            migrationBuilder.DropTable(
                name: "type_sanction");

            migrationBuilder.DropTable(
                name: "type_incident");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000060"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000061"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000062"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000063"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000064"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000065"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000066"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000067"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000068"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000069"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000070"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000071"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000072"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000073"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000074"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000075"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000076"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000077"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000078"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000079"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000080"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000081"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000082"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000060"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000061"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000062"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000063"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000064"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000065"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000066"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000067"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000068"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000069"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000070"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000071"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000072"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000073"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000074"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000075"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000076"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000077"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000078"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000079"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000080"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000081"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000082"));
        }
    }
}
