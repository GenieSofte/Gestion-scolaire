using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AnneeEvaluationNotation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bareme_notation",
                columns: table => new
                {
                    bareme_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note_maximale = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    regle_arrondi = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bareme_notation", x => x.bareme_id);
                    table.ForeignKey(
                        name: "FK_bareme_notation_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "coefficient_matiere",
                columns: table => new
                {
                    coefficient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    matiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    niveau_classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    coefficient = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_coefficient_matiere", x => x.coefficient_id);
                    table.ForeignKey(
                        name: "FK_coefficient_matiere_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_coefficient_matiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_coefficient_matiere_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_coefficient_matiere_niveau_classe_niveau_classe_id",
                        column: x => x.niveau_classe_id,
                        principalTable: "niveau_classe",
                        principalColumn: "niveau_classe_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "periode_notation",
                columns: table => new
                {
                    periode_id = table.Column<Guid>(type: "uuid", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    date_debut = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_fin = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cloturee = table.Column<bool>(type: "boolean", nullable: false),
                    en_cours = table.Column<bool>(type: "boolean", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_periode_notation", x => x.periode_id);
                    table.ForeignKey(
                        name: "FK_periode_notation_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_periode_notation_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "statut_eleve",
                columns: table => new
                {
                    statut_eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statut_eleve", x => x.statut_eleve_id);
                    table.ForeignKey(
                        name: "FK_statut_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_evaluation",
                columns: table => new
                {
                    type_evaluation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    systeme = table.Column<bool>(type: "boolean", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_evaluation", x => x.type_evaluation_id);
                    table.ForeignKey(
                        name: "FK_type_evaluation_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "eleve",
                columns: table => new
                {
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero_matricule = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    prenom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    date_naissance = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sexe = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    statut_eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actif = table.Column<bool>(type: "boolean", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eleve", x => x.eleve_id);
                    table.ForeignKey(
                        name: "FK_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eleve_statut_eleve_statut_eleve_id",
                        column: x => x.statut_eleve_id,
                        principalTable: "statut_eleve",
                        principalColumn: "statut_eleve_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "evaluation",
                columns: table => new
                {
                    evaluation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    periode_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    matiere_id = table.Column<Guid>(type: "uuid", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_evaluation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    note_maximale = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    coefficient = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    date_evaluation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    soumis_par = table.Column<Guid>(type: "uuid", nullable: true),
                    valide_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evaluation", x => x.evaluation_id);
                    table.ForeignKey(
                        name: "FK_evaluation_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_evaluation_enseignant_enseignant_id",
                        column: x => x.enseignant_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_evaluation_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_evaluation_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_evaluation_periode_notation_periode_id",
                        column: x => x.periode_id,
                        principalTable: "periode_notation",
                        principalColumn: "periode_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_evaluation_type_evaluation_type_evaluation_id",
                        column: x => x.type_evaluation_id,
                        principalTable: "type_evaluation",
                        principalColumn: "type_evaluation_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_evaluation_utilisateur_soumis_par",
                        column: x => x.soumis_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_evaluation_utilisateur_valide_par",
                        column: x => x.valide_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "inscription",
                columns: table => new
                {
                    inscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "uuid", nullable: false),
                    classe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_inscription = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    statut_inscription = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    date_validation = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    valide_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inscription", x => x.inscription_id);
                    table.ForeignKey(
                        name: "FK_inscription_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscription_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscription_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscription_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscription_utilisateur_valide_par",
                        column: x => x.valide_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "note",
                columns: table => new
                {
                    note_id = table.Column<Guid>(type: "uuid", nullable: false),
                    evaluation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eleve_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    absent = table.Column<bool>(type: "boolean", nullable: false),
                    cree_par = table.Column<Guid>(type: "uuid", nullable: true),
                    modifie_par = table.Column<Guid>(type: "uuid", nullable: true),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_note", x => x.note_id);
                    table.ForeignKey(
                        name: "FK_note_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_note_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_note_evaluation_evaluation_id",
                        column: x => x.evaluation_id,
                        principalTable: "evaluation",
                        principalColumn: "evaluation_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_note_utilisateur_cree_par",
                        column: x => x.cree_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_note_utilisateur_modifie_par",
                        column: x => x.modifie_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "journal_audit_notes",
                columns: table => new
                {
                    journal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ancienne_valeur = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    nouvelle_valeur = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    motif = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    effectue_par = table.Column<Guid>(type: "uuid", nullable: false),
                    date_creation = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_audit_notes", x => x.journal_id);
                    table.ForeignKey(
                        name: "FK_journal_audit_notes_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_audit_notes_note_note_id",
                        column: x => x.note_id,
                        principalTable: "note",
                        principalColumn: "note_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_audit_notes_utilisateur_effectue_par",
                        column: x => x.effectue_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "module", "portee" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000027"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "statut_eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000028"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "statut_eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000029"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000030"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "eleve", null },
                    { new Guid("00000000-0000-0000-0003-000000000031"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "inscription", null },
                    { new Guid("00000000-0000-0000-0003-000000000032"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "inscription", null },
                    { new Guid("00000000-0000-0000-0003-000000000033"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "periode_notation", null },
                    { new Guid("00000000-0000-0000-0003-000000000034"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "periode_notation", null },
                    { new Guid("00000000-0000-0000-0003-000000000035"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "coefficient_matiere", null },
                    { new Guid("00000000-0000-0000-0003-000000000036"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "coefficient_matiere", null },
                    { new Guid("00000000-0000-0000-0003-000000000037"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "bareme_notation", null },
                    { new Guid("00000000-0000-0000-0003-000000000038"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "bareme_notation", null },
                    { new Guid("00000000-0000-0000-0003-000000000039"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_evaluation", null },
                    { new Guid("00000000-0000-0000-0003-000000000040"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "type_evaluation", null },
                    { new Guid("00000000-0000-0000-0003-000000000041"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "evaluation", null },
                    { new Guid("00000000-0000-0000-0003-000000000042"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "evaluation", null },
                    { new Guid("00000000-0000-0000-0003-000000000043"), "soumettre", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "evaluation", null },
                    { new Guid("00000000-0000-0000-0003-000000000044"), "valider", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "evaluation", null },
                    { new Guid("00000000-0000-0000-0003-000000000045"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "note", null },
                    { new Guid("00000000-0000-0000-0003-000000000046"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "note", null },
                    { new Guid("00000000-0000-0000-0003-000000000047"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "note", null }
                });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000027"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000027"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000028"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000028"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000029"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000029"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000030"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000030"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000031"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000031"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000032"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000032"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000033"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000033"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000034"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000034"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000035"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000035"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000036"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000036"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000037"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000037"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000038"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000038"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000039"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000039"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000040"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000040"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000041"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000041"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000042"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000042"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000043"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000043"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000044"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000044"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000045"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000045"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000046"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000046"), new Guid("00000000-0000-0000-0002-000000000001") },
                    { new Guid("00000000-0000-0000-0004-000000000047"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, new Guid("00000000-0000-0000-0003-000000000047"), new Guid("00000000-0000-0000-0002-000000000001") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_bareme_notation_etablissement_id",
                table: "bareme_notation",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_annee_scolaire_id",
                table: "coefficient_matiere",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_etablissement_id",
                table: "coefficient_matiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_matiere_id_niveau_classe_id_annee_scola~",
                table: "coefficient_matiere",
                columns: new[] { "matiere_id", "niveau_classe_id", "annee_scolaire_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_niveau_classe_id",
                table: "coefficient_matiere",
                column: "niveau_classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_eleve_etablissement_id_nom_prenom",
                table: "eleve",
                columns: new[] { "etablissement_id", "nom", "prenom" });

            migrationBuilder.CreateIndex(
                name: "IX_eleve_etablissement_id_numero_matricule",
                table: "eleve",
                columns: new[] { "etablissement_id", "numero_matricule" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_eleve_etablissement_id_statut_eleve_id",
                table: "eleve",
                columns: new[] { "etablissement_id", "statut_eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_eleve_statut_eleve_id",
                table: "eleve",
                column: "statut_eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_classe_id",
                table: "evaluation",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_enseignant_id",
                table: "evaluation",
                column: "enseignant_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_etablissement_id_classe_id_periode_id",
                table: "evaluation",
                columns: new[] { "etablissement_id", "classe_id", "periode_id" });

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_etablissement_id_statut",
                table: "evaluation",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_matiere_id",
                table: "evaluation",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_periode_id",
                table: "evaluation",
                column: "periode_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_soumis_par",
                table: "evaluation",
                column: "soumis_par");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_type_evaluation_id",
                table: "evaluation",
                column: "type_evaluation_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_valide_par",
                table: "evaluation",
                column: "valide_par");

            migrationBuilder.CreateIndex(
                name: "IX_inscription_annee_scolaire_id",
                table: "inscription",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_inscription_classe_id",
                table: "inscription",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_inscription_eleve_id_annee_scolaire_id",
                table: "inscription",
                columns: new[] { "eleve_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inscription_etablissement_id_classe_id",
                table: "inscription",
                columns: new[] { "etablissement_id", "classe_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inscription_valide_par",
                table: "inscription",
                column: "valide_par");

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_notes_effectue_par",
                table: "journal_audit_notes",
                column: "effectue_par");

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_notes_etablissement_id",
                table: "journal_audit_notes",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_journal_audit_notes_note_id",
                table: "journal_audit_notes",
                column: "note_id");

            migrationBuilder.CreateIndex(
                name: "IX_note_cree_par",
                table: "note",
                column: "cree_par");

            migrationBuilder.CreateIndex(
                name: "IX_note_eleve_id",
                table: "note",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_note_etablissement_id_eleve_id",
                table: "note",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_note_evaluation_id_eleve_id",
                table: "note",
                columns: new[] { "evaluation_id", "eleve_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_note_modifie_par",
                table: "note",
                column: "modifie_par");

            migrationBuilder.CreateIndex(
                name: "IX_periode_notation_annee_scolaire_id",
                table: "periode_notation",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_notation_etablissement_id_annee_scolaire_id",
                table: "periode_notation",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_statut_eleve_etablissement_id",
                table: "statut_eleve",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_evaluation_etablissement_id",
                table: "type_evaluation",
                column: "etablissement_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bareme_notation");

            migrationBuilder.DropTable(
                name: "coefficient_matiere");

            migrationBuilder.DropTable(
                name: "inscription");

            migrationBuilder.DropTable(
                name: "journal_audit_notes");

            migrationBuilder.DropTable(
                name: "note");

            migrationBuilder.DropTable(
                name: "eleve");

            migrationBuilder.DropTable(
                name: "evaluation");

            migrationBuilder.DropTable(
                name: "statut_eleve");

            migrationBuilder.DropTable(
                name: "periode_notation");

            migrationBuilder.DropTable(
                name: "type_evaluation");

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000027"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000028"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000029"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000030"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000031"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000032"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000033"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000034"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000035"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000036"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000037"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000038"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000039"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000040"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000041"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000042"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000043"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000044"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000045"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000046"));

            migrationBuilder.DeleteData(
                table: "role_permission",
                keyColumn: "role_permission_id",
                keyValue: new Guid("00000000-0000-0000-0004-000000000047"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000027"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000028"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000029"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000030"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000031"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000032"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000033"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000034"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000035"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000036"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000037"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000038"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000039"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000040"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000041"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000042"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000043"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000044"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000045"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000046"));

            migrationBuilder.DeleteData(
                table: "permission",
                keyColumn: "permission_id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000047"));
        }
    }
}
