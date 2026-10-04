using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenieSoft.Client.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "changement_sortant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomTable = table.Column<string>(type: "TEXT", nullable: false),
                    EnregistrementId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TypeOperation = table.Column<string>(type: "TEXT", nullable: false),
                    ChampsJson = table.Column<string>(type: "TEXT", nullable: false),
                    HorodatagesChampsJson = table.Column<string>(type: "TEXT", nullable: false),
                    DateEnregistrement = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EstEnvoye = table.Column<bool>(type: "INTEGER", nullable: false),
                    NbTentatives = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    DerniereErreur = table.Column<string>(type: "TEXT", nullable: true),
                    EnQuarantaine = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    DateQuarantaine = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_changement_sortant", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "parametre_local",
                columns: table => new
                {
                    Cle = table.Column<string>(type: "TEXT", nullable: false),
                    Valeur = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parametre_local", x => x.Cle);
                });

            migrationBuilder.CreateTable(
                name: "Pays",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", nullable: false),
                    MinistereEducation = table.Column<string>(type: "TEXT", nullable: false),
                    MinistereEnseignementProfessionnel = table.Column<string>(type: "TEXT", nullable: true),
                    Devise = table.Column<string>(type: "TEXT", nullable: false),
                    LangueOfficielle = table.Column<string>(type: "TEXT", nullable: false),
                    OrganismeExamens = table.Column<string>(type: "TEXT", nullable: true),
                    DateCreation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DateModification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    EstSupprime = table.Column<bool>(type: "INTEGER", nullable: false),
                    SupprimeLe = table.Column<DateTime>(type: "TEXT", nullable: true),
                    SupprimeParId = table.Column<Guid>(type: "TEXT", nullable: true),
                    HorodatagesChamps = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "permission",
                columns: table => new
                {
                    permission_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    module = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    action = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    portee = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permission", x => x.permission_id);
                });

            migrationBuilder.CreateTable(
                name: "session_authentification_locale",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Jeton = table.Column<string>(type: "TEXT", nullable: false),
                    DateExpiration = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EtablissementId = table.Column<Guid>(type: "TEXT", nullable: false),
                    UtilisateurId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_authentification_locale", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "etablissement",
                columns: table => new
                {
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    pays_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    secteur = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ville = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    region = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    actif = table.Column<bool>(type: "INTEGER", nullable: false),
                    logo_url = table.Column<string>(type: "TEXT", nullable: true),
                    telephone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    nom_signataire = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    fonction_signataire = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    numero_agrement = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    version = table.Column<int>(type: "INTEGER", nullable: false),
                    seuil_moyenne_passage = table.Column<decimal>(type: "decimal(4,2)", nullable: false),
                    delai_justification_absence_jours = table.Column<int>(type: "INTEGER", nullable: false),
                    capacite_max_classe = table.Column<int>(type: "INTEGER", nullable: false),
                    blocage_bulletin_si_impaye = table.Column<bool>(type: "INTEGER", nullable: false),
                    generation_matricule_automatique = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etablissement", x => x.etablissement_id);
                    table.ForeignKey(
                        name: "FK_etablissement_Pays_pays_id",
                        column: x => x.pays_id,
                        principalTable: "Pays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "annee_scolaire",
                columns: table => new
                {
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    date_debut = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_fin = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_annee_scolaire", x => x.annee_scolaire_id);
                    table.ForeignKey(
                        name: "FK_annee_scolaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "appareil",
                columns: table => new
                {
                    appareil_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom_appareil = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    type_appareil = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    derniere_sync = table.Column<DateTime>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appareil", x => x.appareil_id);
                    table.ForeignKey(
                        name: "FK_appareil_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bareme_notation",
                columns: table => new
                {
                    bareme_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    note_maximale = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    regle_arrondi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "etablissement_cycle_actif",
                columns: table => new
                {
                    etablissement_cycle_actif_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    cycle = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_activation = table.Column<DateTime>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etablissement_cycle_actif", x => x.etablissement_cycle_actif_id);
                    table.ForeignKey(
                        name: "FK_etablissement_cycle_actif_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "etablissement_type_enseignement_actif",
                columns: table => new
                {
                    etablissement_type_enseignement_actif_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_enseignement = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_activation = table.Column<DateTime>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_etablissement_type_enseignement_actif", x => x.etablissement_type_enseignement_actif_id);
                    table.ForeignKey(
                        name: "FK_etablissement_type_enseignement_actif_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "gabarit_bulletin",
                columns: table => new
                {
                    gabarit_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    entete_html = table.Column<string>(type: "TEXT", nullable: true),
                    pied_page_html = table.Column<string>(type: "TEXT", nullable: true),
                    configuration_mise_page = table.Column<string>(type: "jsonb", nullable: true),
                    par_defaut = table.Column<bool>(type: "INTEGER", nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    validation_avant_publication = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gabarit_bulletin", x => x.gabarit_id);
                    table.ForeignKey(
                        name: "FK_gabarit_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "matiere",
                columns: table => new
                {
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_matiere", x => x.matiere_id);
                    table.ForeignKey(
                        name: "FK_matiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mode_paiement",
                columns: table => new
                {
                    mode_paiement_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mode_paiement", x => x.mode_paiement_id);
                    table.ForeignKey(
                        name: "FK_mode_paiement_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "motif_absence",
                columns: table => new
                {
                    motif_absence_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "niveau_classe",
                columns: table => new
                {
                    niveau_classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    cycle = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_niveau_classe", x => x.niveau_classe_id);
                    table.ForeignKey(
                        name: "FK_niveau_classe_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "periode_frais",
                columns: table => new
                {
                    periode_frais_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_periode_frais", x => x.periode_frais_id);
                    table.ForeignKey(
                        name: "FK_periode_frais_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: true),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "statut_eleve",
                columns: table => new
                {
                    statut_eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    compte_comme_actif = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "statut_enseignant",
                columns: table => new
                {
                    statut_enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statut_enseignant", x => x.statut_enseignant_id);
                    table.ForeignKey(
                        name: "FK_statut_enseignant_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tuteur",
                columns: table => new
                {
                    tuteur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    prenom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    lien_parente = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    telephone_principal = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    telephone_secondaire = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    est_payeur = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tuteur", x => x.tuteur_id);
                    table.ForeignKey(
                        name: "FK_tuteur_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_document",
                columns: table => new
                {
                    type_document_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    obligatoire = table.Column<bool>(type: "INTEGER", nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_document", x => x.type_document_id);
                    table.ForeignKey(
                        name: "FK_type_document_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_evaluation",
                columns: table => new
                {
                    type_evaluation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "type_filiere",
                columns: table => new
                {
                    type_filiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_filiere", x => x.type_filiere_id);
                    table.ForeignKey(
                        name: "FK_type_filiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_frais",
                columns: table => new
                {
                    type_frais_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    obligatoire = table.Column<bool>(type: "INTEGER", nullable: false),
                    recurrent = table.Column<bool>(type: "INTEGER", nullable: false),
                    montant_defaut = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_type_frais", x => x.type_frais_id);
                    table.ForeignKey(
                        name: "FK_type_frais_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "type_incident",
                columns: table => new
                {
                    type_incident_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                    type_sanction_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    libelle = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    systeme = table.Column<bool>(type: "INTEGER", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "utilisateur",
                columns: table => new
                {
                    utilisateur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom_utilisateur = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    mot_de_passe_hash = table.Column<string>(type: "TEXT", nullable: false),
                    nom_complet = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    telephone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    actif = table.Column<bool>(type: "INTEGER", nullable: false),
                    derniere_connexion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    tentatives_echec = table.Column<int>(type: "INTEGER", nullable: false),
                    verrouille_jusqu_a = table.Column<DateTime>(type: "TEXT", nullable: true),
                    doit_changer_mot_de_passe = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    version = table.Column<int>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "periode_notation",
                columns: table => new
                {
                    periode_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    date_debut = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_fin = table.Column<DateTime>(type: "TEXT", nullable: false),
                    cloturee = table.Column<bool>(type: "INTEGER", nullable: false),
                    en_cours = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "session_examen",
                columns: table => new
                {
                    session_examen_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    etape = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_examen", x => x.session_examen_id);
                    table.ForeignKey(
                        name: "FK_session_examen_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_session_examen_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_synchronisation",
                columns: table => new
                {
                    sync_log_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    appareil_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    debut_sync = table.Column<DateTime>(type: "TEXT", nullable: false),
                    fin_sync = table.Column<DateTime>(type: "TEXT", nullable: true),
                    enregistrements_pousses = table.Column<int>(type: "INTEGER", nullable: true),
                    enregistrements_tires = table.Column<int>(type: "INTEGER", nullable: true),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_synchronisation", x => x.sync_log_id);
                    table.ForeignKey(
                        name: "FK_journal_synchronisation_appareil_appareil_id",
                        column: x => x.appareil_id,
                        principalTable: "appareil",
                        principalColumn: "appareil_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_synchronisation_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "coefficient_matiere",
                columns: table => new
                {
                    coefficient_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    niveau_classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    coefficient = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "role_permission",
                columns: table => new
                {
                    role_permission_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    permission_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}")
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
                name: "eleve",
                columns: table => new
                {
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    numero_matricule = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    prenom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    date_naissance = table.Column<DateTime>(type: "TEXT", nullable: false),
                    sexe = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    statut_eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    actif = table.Column<bool>(type: "INTEGER", nullable: false),
                    lieu_naissance = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    etablissement_precedent = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    photo_nom_fichier = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "enseignant",
                columns: table => new
                {
                    enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code_enseignant = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    prenom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    sexe = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    telephone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    qualification = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    statut_enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    specialite = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    actif = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_enseignant", x => x.enseignant_id);
                    table.ForeignKey(
                        name: "FK_enseignant_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_enseignant_statut_enseignant_statut_enseignant_id",
                        column: x => x.statut_enseignant_id,
                        principalTable: "statut_enseignant",
                        principalColumn: "statut_enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "filiere",
                columns: table => new
                {
                    filiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    type_filiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filiere", x => x.filiere_id);
                    table.ForeignKey(
                        name: "FK_filiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filiere_type_filiere_type_filiere_id",
                        column: x => x.type_filiere_id,
                        principalTable: "type_filiere",
                        principalColumn: "type_filiere_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "grille_tarifaire",
                columns: table => new
                {
                    grille_tarifaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_frais_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    periode_frais_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    secteur = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    type_enseignement = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    montant = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grille_tarifaire", x => x.grille_tarifaire_id);
                    table.ForeignKey(
                        name: "FK_grille_tarifaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grille_tarifaire_periode_frais_periode_frais_id",
                        column: x => x.periode_frais_id,
                        principalTable: "periode_frais",
                        principalColumn: "periode_frais_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grille_tarifaire_type_frais_type_frais_id",
                        column: x => x.type_frais_id,
                        principalTable: "type_frais",
                        principalColumn: "type_frais_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_audit",
                columns: table => new
                {
                    journal_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    utilisateur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    action = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    module = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    type_entite = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    entite_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    anciennes_valeurs = table.Column<string>(type: "jsonb", nullable: true),
                    nouvelles_valeurs = table.Column<string>(type: "jsonb", nullable: true),
                    horodatage = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "journal_conflit",
                columns: table => new
                {
                    conflit_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom_table = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    enregistrement_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    appareil_source_1 = table.Column<Guid>(type: "TEXT", nullable: true),
                    appareil_source_2 = table.Column<Guid>(type: "TEXT", nullable: true),
                    donnees_conflit = table.Column<string>(type: "jsonb", nullable: true),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    detecte_le = table.Column<DateTime>(type: "TEXT", nullable: false),
                    resolu_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    resolu_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    journal_audit_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_conflit", x => x.conflit_id);
                    table.ForeignKey(
                        name: "FK_journal_conflit_appareil_appareil_source_1",
                        column: x => x.appareil_source_1,
                        principalTable: "appareil",
                        principalColumn: "appareil_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_journal_conflit_appareil_appareil_source_2",
                        column: x => x.appareil_source_2,
                        principalTable: "appareil",
                        principalColumn: "appareil_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_journal_conflit_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_conflit_utilisateur_resolu_par",
                        column: x => x.resolu_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "utilisateur_role",
                columns: table => new
                {
                    utilisateur_role_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    utilisateur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_principal = table.Column<bool>(type: "INTEGER", nullable: false),
                    attribue_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "alerte_absence",
                columns: table => new
                {
                    alerte_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_alerte = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    seuil_atteint = table.Column<int>(type: "INTEGER", nullable: true),
                    message = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                    autorisation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    heure_debut = table.Column<TimeSpan>(type: "time", nullable: true),
                    heure_fin = table.Column<TimeSpan>(type: "time", nullable: true),
                    motif = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    nom_personne_autorisee = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    telephone_personne_autorisee = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    consentement_parent_papier = table.Column<bool>(type: "INTEGER", nullable: false),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    enregistre_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "document_eleve",
                columns: table => new
                {
                    document_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_document_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    chemin_fichier = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    fourni = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_eleve", x => x.document_id);
                    table.ForeignKey(
                        name: "FK_document_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_eleve_type_document_type_document_id",
                        column: x => x.type_document_id,
                        principalTable: "type_document",
                        principalColumn: "type_document_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_genere",
                columns: table => new
                {
                    document_genere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_document = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    chemin_fichier = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    genere_le = table.Column<DateTime>(type: "TEXT", nullable: false),
                    genere_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_genere", x => x.document_genere_id);
                    table.ForeignKey(
                        name: "FK_document_genere_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_genere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_genere_utilisateur_genere_par",
                        column: x => x.genere_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "echeancier",
                columns: table => new
                {
                    echeancier_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_frais_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    periode_frais_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    montant_total = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    echeance = table.Column<DateTime>(type: "TEXT", nullable: true),
                    montant_paye = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    solde = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_echeancier", x => x.echeancier_id);
                    table.ForeignKey(
                        name: "FK_echeancier_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeancier_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeancier_periode_frais_periode_frais_id",
                        column: x => x.periode_frais_id,
                        principalTable: "periode_frais",
                        principalColumn: "periode_frais_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_echeancier_type_frais_type_frais_id",
                        column: x => x.type_frais_id,
                        principalTable: "type_frais",
                        principalColumn: "type_frais_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "eleve_tuteur",
                columns: table => new
                {
                    eleve_tuteur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    tuteur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    contact_urgence = table.Column<bool>(type: "INTEGER", nullable: false),
                    ordre_priorite = table.Column<int>(type: "INTEGER", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eleve_tuteur", x => x.eleve_tuteur_id);
                    table.ForeignKey(
                        name: "FK_eleve_tuteur_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eleve_tuteur_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eleve_tuteur_tuteur_tuteur_id",
                        column: x => x.tuteur_id,
                        principalTable: "tuteur",
                        principalColumn: "tuteur_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "historique_scolaire",
                columns: table => new
                {
                    historique_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    nom_etablissement = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    niveau_classe = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    moyenne_generale = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    rang = table.Column<int>(type: "INTEGER", nullable: true),
                    decision = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historique_scolaire", x => x.historique_id);
                    table.ForeignKey(
                        name: "FK_historique_scolaire_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_scolaire_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "historique_statut_eleve",
                columns: table => new
                {
                    historique_statut_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ancien_statut = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    nouveau_statut = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    change_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_changement = table.Column<DateTime>(type: "TEXT", nullable: false),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historique_statut_eleve", x => x.historique_statut_id);
                    table.ForeignKey(
                        name: "FK_historique_statut_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_statut_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_historique_statut_eleve_utilisateur_change_par",
                        column: x => x.change_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "recu",
                columns: table => new
                {
                    recu_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    numero_recu = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    paiement_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    montant = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    motif = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    date_emission = table.Column<DateTime>(type: "TEXT", nullable: false),
                    emis_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    annule = table.Column<bool>(type: "INTEGER", nullable: false),
                    motif_annulation = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recu", x => x.recu_id);
                    table.ForeignKey(
                        name: "FK_recu_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recu_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_recu_utilisateur_emis_par",
                        column: x => x.emis_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "synthese_financiere_eleve",
                columns: table => new
                {
                    synthese_financiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    total_du = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    total_paye = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    solde_restant = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    statut_paiement = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_synthese_financiere_eleve", x => x.synthese_financiere_id);
                    table.ForeignKey(
                        name: "FK_synthese_financiere_eleve_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_financiere_eleve_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "enseignant_matiere",
                columns: table => new
                {
                    enseignant_matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_enseignant_matiere", x => x.enseignant_matiere_id);
                    table.ForeignKey(
                        name: "FK_enseignant_matiere_enseignant_enseignant_id",
                        column: x => x.enseignant_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_enseignant_matiere_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_enseignant_matiere_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "classe",
                columns: table => new
                {
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    niveau_classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    filiere_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    capacite = table.Column<int>(type: "INTEGER", nullable: true),
                    cycle = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    type_enseignement = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    salle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_classe", x => x.classe_id);
                    table.ForeignKey(
                        name: "FK_classe_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_classe_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_classe_filiere_filiere_id",
                        column: x => x.filiere_id,
                        principalTable: "filiere",
                        principalColumn: "filiere_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_classe_niveau_classe_niveau_classe_id",
                        column: x => x.niveau_classe_id,
                        principalTable: "niveau_classe",
                        principalColumn: "niveau_classe_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "paiement",
                columns: table => new
                {
                    paiement_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    echeancier_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    montant = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    date_paiement = table.Column<DateTime>(type: "TEXT", nullable: false),
                    mode_paiement_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    reference_transaction = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    recu_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    enregistre_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paiement", x => x.paiement_id);
                    table.ForeignKey(
                        name: "FK_paiement_echeancier_echeancier_id",
                        column: x => x.echeancier_id,
                        principalTable: "echeancier",
                        principalColumn: "echeancier_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_mode_paiement_mode_paiement_id",
                        column: x => x.mode_paiement_id,
                        principalTable: "mode_paiement",
                        principalColumn: "mode_paiement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_paiement_recu_recu_id",
                        column: x => x.recu_id,
                        principalTable: "recu",
                        principalColumn: "recu_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_paiement_utilisateur_enregistre_par",
                        column: x => x.enregistre_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "affectation_enseignant",
                columns: table => new
                {
                    affectation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    coefficient = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    heures_par_semaine = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    professeur_principal = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_affectation_enseignant", x => x.affectation_id);
                    table.ForeignKey(
                        name: "FK_affectation_enseignant_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_affectation_enseignant_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_affectation_enseignant_enseignant_enseignant_id",
                        column: x => x.enseignant_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_affectation_enseignant_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_affectation_enseignant_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "candidat_examen",
                columns: table => new
                {
                    candidat_examen_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    session_examen_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    resultat = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidat_examen", x => x.candidat_examen_id);
                    table.ForeignKey(
                        name: "FK_candidat_examen_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_candidat_examen_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_candidat_examen_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_candidat_examen_session_examen_session_examen_id",
                        column: x => x.session_examen_id,
                        principalTable: "session_examen",
                        principalColumn: "session_examen_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "creneau_edt",
                columns: table => new
                {
                    creneau_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    jour_semaine = table.Column<int>(type: "INTEGER", nullable: false),
                    heure_debut = table.Column<TimeSpan>(type: "time", nullable: false),
                    heure_fin = table.Column<TimeSpan>(type: "time", nullable: false),
                    salle = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_creneau_edt", x => x.creneau_id);
                    table.ForeignKey(
                        name: "FK_creneau_edt_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_creneau_edt_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_creneau_edt_enseignant_enseignant_id",
                        column: x => x.enseignant_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_creneau_edt_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_creneau_edt_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "evaluation",
                columns: table => new
                {
                    evaluation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    periode_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    enseignant_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_evaluation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    note_maximale = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    coefficient = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    date_evaluation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    soumis_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    valide_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "incident_disciplinaire",
                columns: table => new
                {
                    incident_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    lieu = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    type_incident_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    gravite = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    description = table.Column<string>(type: "TEXT", nullable: true),
                    statut = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "inscription",
                columns: table => new
                {
                    inscription_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_inscription = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    statut_inscription = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    date_validation = table.Column<DateTime>(type: "TEXT", nullable: true),
                    valide_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "presence",
                columns: table => new
                {
                    presence_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    motif_absence_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    justification_statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    enregistre_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "stage",
                columns: table => new
                {
                    stage_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    annee_scolaire_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom_entreprise = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    adresse_entreprise = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    theme_stage = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    enseignant_tuteur_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    nom_maitre_stage = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    telephone_maitre_stage = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    email_maitre_stage = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    date_debut = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_fin = table.Column<DateTime>(type: "TEXT", nullable: false),
                    note_finale = table.Column<decimal>(type: "decimal(6,2)", nullable: true),
                    note_sur = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    appreciation = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stage", x => x.stage_id);
                    table.ForeignKey(
                        name: "FK_stage_annee_scolaire_annee_scolaire_id",
                        column: x => x.annee_scolaire_id,
                        principalTable: "annee_scolaire",
                        principalColumn: "annee_scolaire_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stage_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stage_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stage_enseignant_enseignant_tuteur_id",
                        column: x => x.enseignant_tuteur_id,
                        principalTable: "enseignant",
                        principalColumn: "enseignant_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stage_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "synthese_periode_eleve",
                columns: table => new
                {
                    synthese_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    periode_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    moyennes_matieres = table.Column<string>(type: "jsonb", nullable: true),
                    moyenne_generale = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    rang = table.Column<int>(type: "INTEGER", nullable: true),
                    effectif_classe = table.Column<int>(type: "INTEGER", nullable: true),
                    validee = table.Column<bool>(type: "INTEGER", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "note",
                columns: table => new
                {
                    note_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    evaluation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    note = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    absent = table.Column<bool>(type: "INTEGER", nullable: false),
                    cree_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    modifie_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "sanction",
                columns: table => new
                {
                    sanction_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    incident_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    type_sanction_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    date_debut = table.Column<DateTime>(type: "TEXT", nullable: true),
                    date_fin = table.Column<DateTime>(type: "TEXT", nullable: true),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    motif_annulation = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    decide_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    valide_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "bulletin",
                columns: table => new
                {
                    bulletin_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    inscription_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    periode_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    eleve_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    classe_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    version = table.Column<int>(type: "INTEGER", nullable: false),
                    statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    chemin_fichier = table.Column<string>(type: "TEXT", nullable: true),
                    genere_par = table.Column<Guid>(type: "TEXT", nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bulletin", x => x.bulletin_id);
                    table.ForeignKey(
                        name: "FK_bulletin_classe_classe_id",
                        column: x => x.classe_id,
                        principalTable: "classe",
                        principalColumn: "classe_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_eleve_eleve_id",
                        column: x => x.eleve_id,
                        principalTable: "eleve",
                        principalColumn: "eleve_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_inscription_inscription_id",
                        column: x => x.inscription_id,
                        principalTable: "inscription",
                        principalColumn: "inscription_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_periode_notation_periode_id",
                        column: x => x.periode_id,
                        principalTable: "periode_notation",
                        principalColumn: "periode_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bulletin_utilisateur_genere_par",
                        column: x => x.genere_par,
                        principalTable: "utilisateur",
                        principalColumn: "utilisateur_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "journal_audit_notes",
                columns: table => new
                {
                    journal_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    note_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    action = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ancienne_valeur = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    nouvelle_valeur = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    motif = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    effectue_par = table.Column<Guid>(type: "TEXT", nullable: false),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "ligne_bulletin",
                columns: table => new
                {
                    ligne_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    bulletin_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    matiere_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    nom_matiere = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    coefficient = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    nom_enseignant = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    moyenne_eleve = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    moyenne_classe = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    rang_matiere = table.Column<int>(type: "INTEGER", nullable: true),
                    appreciation = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ligne_bulletin", x => x.ligne_id);
                    table.ForeignKey(
                        name: "FK_ligne_bulletin_bulletin_bulletin_id",
                        column: x => x.bulletin_id,
                        principalTable: "bulletin",
                        principalColumn: "bulletin_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ligne_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ligne_bulletin_matiere_matiere_id",
                        column: x => x.matiere_id,
                        principalTable: "matiere",
                        principalColumn: "matiere_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "synthese_bulletin",
                columns: table => new
                {
                    synthese_bulletin_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    bulletin_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    moyenne_generale = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    moyenne_classe = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    rang = table.Column<int>(type: "INTEGER", nullable: true),
                    effectif_classe = table.Column<int>(type: "INTEGER", nullable: true),
                    commentaire_direction = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    decision = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    date_creation = table.Column<DateTime>(type: "TEXT", nullable: false),
                    date_modification = table.Column<DateTime>(type: "TEXT", nullable: true),
                    est_supprime = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    supprime_le = table.Column<DateTime>(type: "TEXT", nullable: true),
                    supprime_par_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    horodatages_champs = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "{}"),
                    etablissement_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_synthese_bulletin", x => x.synthese_bulletin_id);
                    table.ForeignKey(
                        name: "FK_synthese_bulletin_bulletin_bulletin_id",
                        column: x => x.bulletin_id,
                        principalTable: "bulletin",
                        principalColumn: "bulletin_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_synthese_bulletin_etablissement_etablissement_id",
                        column: x => x.etablissement_id,
                        principalTable: "etablissement",
                        principalColumn: "etablissement_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "gabarit_bulletin",
                columns: new[] { "gabarit_id", "configuration_mise_page", "date_creation", "date_modification", "entete_html", "etablissement_id", "horodatages_champs", "nom", "par_defaut", "pied_page_html", "supprime_le", "supprime_par_id", "systeme", "validation_avant_publication" },
                values: new object[] { new Guid("00000000-0000-0000-0005-000000000001"), null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "{}", "Gabarit standard", true, null, null, null, true, false });

            migrationBuilder.InsertData(
                table: "permission",
                columns: new[] { "permission_id", "action", "date_creation", "date_modification", "horodatages_champs", "module", "portee", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000001"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "utilisateur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000002"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "utilisateur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000003"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "utilisateur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000004"), "desactiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "utilisateur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000005"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000006"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000007"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "annee_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000008"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "annee_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000009"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000010"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000011"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000012"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000013"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "statut_enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000014"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "statut_enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000015"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000016"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000017"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "matiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000018"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "matiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000019"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "niveau_classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000020"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "niveau_classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000021"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000022"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000023"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "affectation_enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000024"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "affectation_enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000025"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement_cycle", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000026"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement_cycle", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000027"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "statut_eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000028"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "statut_eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000029"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000030"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000031"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "inscription", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000032"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "inscription", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000033"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000034"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000035"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "coefficient_matiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000036"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "coefficient_matiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000037"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "bareme_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000038"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "bareme_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000039"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000040"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000041"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000042"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000043"), "soumettre", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000044"), "valider", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000045"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "note", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000046"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "note", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000047"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "note", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000048"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "tuteur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000049"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "tuteur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000050"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "eleve_tuteur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000051"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "eleve_tuteur", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000052"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_document", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000053"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_document", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000054"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "document_eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000055"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "document_eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000056"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "historique_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000057"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "historique_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000058"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000059"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "historique_statut_eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000060"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "motif_absence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000061"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "motif_absence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000062"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "presence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000063"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "presence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000064"), "justifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "presence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000065"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "autorisation_sortie", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000066"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "autorisation_sortie", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000067"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "autorisation_sortie", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000068"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "alerte_absence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000069"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "alerte_absence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000070"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "alerte_absence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000071"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_incident", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000072"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_incident", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000073"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "incident_disciplinaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000074"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "incident_disciplinaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000075"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "incident_disciplinaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000076"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_sanction", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000077"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_sanction", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000078"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "sanction", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000079"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "sanction", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000080"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "sanction", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000081"), "generer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "synthese_periode", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000082"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "synthese_periode", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000083"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_frais", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000084"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_frais", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000085"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_frais", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000086"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_frais", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000087"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "mode_paiement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000088"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "mode_paiement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000089"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "echeancier", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000090"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "echeancier", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000091"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "paiement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000092"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "paiement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000093"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "recu", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000094"), "annuler", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "recu", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000095"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "synthese_financiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000096"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "gabarit_bulletin", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000097"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "gabarit_bulletin", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000098"), "generer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "bulletin", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000099"), "publier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "bulletin", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000100"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "bulletin", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000101"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "appareil", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000102"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "appareil", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000103"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_synchronisation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000104"), "commencer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_synchronisation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000105"), "terminer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_synchronisation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000106"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_conflit", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000107"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_conflit", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000108"), "changer_statut", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_conflit", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000109"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "creneau_edt", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000110"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "creneau_edt", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000111"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "creneau_edt", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000112"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "document_genere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000113"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "document_genere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000114"), "pousser", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "synchronisation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000115"), "tirer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "synchronisation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000116"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000117"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000118"), "desactiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000119"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "document_enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000120"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "document_enseignant", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000121"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "matiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000122"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "matiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000123"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000124"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "presence", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000125"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000126"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000127"), "transmettre", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000128"), "convoquer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "session_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000129"), "enregistrer_resultat", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "candidat_examen", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000130"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement_type_enseignement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000131"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "etablissement_type_enseignement", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000132"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000133"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000134"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "journal_audit", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000135"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "eleve", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000136"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "annee_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000137"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "annee_scolaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000138"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000139"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "periode_notation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000140"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "niveau_classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000141"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "niveau_classe", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000142"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000143"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "type_evaluation", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000144"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000145"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "filiere", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000146"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000147"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "grille_tarifaire", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000148"), "consulter", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "stage", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000149"), "creer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "stage", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000150"), "modifier", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "stage", null, null, null },
                    { new Guid("00000000-0000-0000-0003-000000000151"), "archiver", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "{}", "stage", null, null, null }
                });

            migrationBuilder.InsertData(
                table: "role",
                columns: new[] { "role_id", "code", "date_creation", "date_modification", "description", "etablissement_id", "horodatages_champs", "nom", "supprime_le", "supprime_par_id", "systeme" },
                values: new object[] { new Guid("00000000-0000-0000-0002-000000000001"), "ADMINISTRATEUR", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Accès complet à l'établissement", null, "{}", "Administrateur", null, null, true });

            migrationBuilder.InsertData(
                table: "role_permission",
                columns: new[] { "role_permission_id", "date_creation", "date_modification", "etablissement_id", "horodatages_champs", "permission_id", "role_id", "supprime_le", "supprime_par_id" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0004-000000000001"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000001"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000002"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000002"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000003"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000003"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000004"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000004"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000005"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000005"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000006"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000006"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000007"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000007"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000008"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000008"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000009"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000009"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000010"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000010"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000011"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000011"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000012"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000012"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000013"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000013"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000014"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000014"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000015"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000015"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000016"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000016"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000017"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000017"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000018"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000018"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000019"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000019"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000020"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000020"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000021"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000021"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000022"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000022"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000023"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000023"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000024"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000024"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000025"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000025"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000026"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000026"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000027"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000027"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000028"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000028"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000029"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000029"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000030"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000030"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000031"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000031"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000032"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000032"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000033"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000033"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000034"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000034"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000035"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000035"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000036"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000036"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000037"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000037"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000038"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000038"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000039"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000039"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000040"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000040"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000041"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000041"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000042"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000042"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000043"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000043"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000044"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000044"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000045"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000045"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000046"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000046"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000047"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000047"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000048"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000048"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000049"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000049"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000050"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000050"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000051"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000051"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000052"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000052"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000053"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000053"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000054"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000054"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000055"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000055"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000056"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000056"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000057"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000057"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000058"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000058"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000059"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000059"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000060"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000060"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000061"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000061"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000062"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000062"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000063"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000063"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000064"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000064"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000065"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000065"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000066"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000066"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000067"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000067"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000068"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000068"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000069"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000069"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000070"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000070"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000071"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000071"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000072"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000072"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000073"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000073"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000074"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000074"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000075"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000075"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000076"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000076"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000077"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000077"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000078"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000078"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000079"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000079"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000080"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000080"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000081"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000081"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000082"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000082"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000083"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000083"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000084"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000084"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000085"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000085"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000086"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000086"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000087"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000087"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000088"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000088"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000089"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000089"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000090"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000090"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000091"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000091"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000092"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000092"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000093"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000093"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000094"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000094"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000095"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000095"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000096"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000096"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000097"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000097"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000098"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000098"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000099"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000099"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000100"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000100"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000101"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000101"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000102"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000102"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000103"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000103"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000104"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000104"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000105"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000105"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000106"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000106"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000107"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000107"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000108"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000108"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000109"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000109"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000110"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000110"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000111"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000111"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000112"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000112"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000113"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000113"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000114"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000114"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000115"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000115"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000116"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000116"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000117"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000117"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000118"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000118"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000119"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000119"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000120"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000120"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000121"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000121"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000122"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000122"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000123"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000123"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000124"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000124"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000125"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000125"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000126"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000126"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000127"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000127"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000128"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000128"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000129"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000129"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000130"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000130"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000131"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000131"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000132"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000132"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000133"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000133"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000134"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000134"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000135"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000135"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000136"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000136"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000137"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000137"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000138"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000138"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000139"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000139"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000140"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000140"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000141"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000141"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000142"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000142"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000143"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000143"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000144"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000144"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000145"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000145"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000146"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000146"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000147"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000147"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000148"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000148"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000149"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000149"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000150"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000150"), new Guid("00000000-0000-0000-0002-000000000001"), null, null },
                    { new Guid("00000000-0000-0000-0004-000000000151"), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, "{}", new Guid("00000000-0000-0000-0003-000000000151"), new Guid("00000000-0000-0000-0002-000000000001"), null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_affectation_enseignant_annee_scolaire_id",
                table: "affectation_enseignant",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_affectation_enseignant_classe_id_matiere_id",
                table: "affectation_enseignant",
                columns: new[] { "classe_id", "matiere_id" });

            migrationBuilder.CreateIndex(
                name: "IX_affectation_enseignant_enseignant_id_annee_scolaire_id",
                table: "affectation_enseignant",
                columns: new[] { "enseignant_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_affectation_enseignant_etablissement_id",
                table: "affectation_enseignant",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_affectation_enseignant_matiere_id",
                table: "affectation_enseignant",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_alerte_absence_eleve_id",
                table: "alerte_absence",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_alerte_absence_etablissement_id_statut",
                table: "alerte_absence",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_annee_scolaire_etablissement_id",
                table: "annee_scolaire",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_appareil_etablissement_id",
                table: "appareil",
                column: "etablissement_id");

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
                name: "IX_bareme_notation_etablissement_id",
                table: "bareme_notation",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_classe_id",
                table: "bulletin",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_eleve_id",
                table: "bulletin",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_etablissement_id_eleve_id_periode_id",
                table: "bulletin",
                columns: new[] { "etablissement_id", "eleve_id", "periode_id" });

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_genere_par",
                table: "bulletin",
                column: "genere_par");

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_inscription_id_periode_id_version",
                table: "bulletin",
                columns: new[] { "inscription_id", "periode_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bulletin_periode_id",
                table: "bulletin",
                column: "periode_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_classe_id",
                table: "candidat_examen",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_eleve_id",
                table: "candidat_examen",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_etablissement_id",
                table: "candidat_examen",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_session_examen_id",
                table: "candidat_examen",
                column: "session_examen_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidat_examen_session_examen_id_eleve_id",
                table: "candidat_examen",
                columns: new[] { "session_examen_id", "eleve_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_changement_sortant_EstEnvoye_EnQuarantaine",
                table: "changement_sortant",
                columns: new[] { "EstEnvoye", "EnQuarantaine" });

            migrationBuilder.CreateIndex(
                name: "IX_classe_annee_scolaire_id",
                table: "classe",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_classe_etablissement_id_annee_scolaire_id",
                table: "classe",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_classe_etablissement_id_niveau_classe_id",
                table: "classe",
                columns: new[] { "etablissement_id", "niveau_classe_id" });

            migrationBuilder.CreateIndex(
                name: "IX_classe_filiere_id",
                table: "classe",
                column: "filiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_classe_niveau_classe_id",
                table: "classe",
                column: "niveau_classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_annee_scolaire_id",
                table: "coefficient_matiere",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_etablissement_id",
                table: "coefficient_matiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_matiere_id_niveau_classe_id_annee_scolaire_id",
                table: "coefficient_matiere",
                columns: new[] { "matiere_id", "niveau_classe_id", "annee_scolaire_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_coefficient_matiere_niveau_classe_id",
                table: "coefficient_matiere",
                column: "niveau_classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_creneau_edt_annee_scolaire_id",
                table: "creneau_edt",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_creneau_edt_classe_id",
                table: "creneau_edt",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_creneau_edt_enseignant_id_jour_semaine",
                table: "creneau_edt",
                columns: new[] { "enseignant_id", "jour_semaine" });

            migrationBuilder.CreateIndex(
                name: "IX_creneau_edt_etablissement_id_classe_id",
                table: "creneau_edt",
                columns: new[] { "etablissement_id", "classe_id" });

            migrationBuilder.CreateIndex(
                name: "IX_creneau_edt_matiere_id",
                table: "creneau_edt",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_eleve_eleve_id",
                table: "document_eleve",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_eleve_etablissement_id_eleve_id",
                table: "document_eleve",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_document_eleve_type_document_id",
                table: "document_eleve",
                column: "type_document_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_genere_eleve_id",
                table: "document_genere",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_genere_etablissement_id_eleve_id",
                table: "document_genere",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_document_genere_genere_par",
                table: "document_genere",
                column: "genere_par");

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_eleve_id",
                table: "echeancier",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_etablissement_id_eleve_id",
                table: "echeancier",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_etablissement_id_statut",
                table: "echeancier",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_periode_frais_id",
                table: "echeancier",
                column: "periode_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_echeancier_type_frais_id",
                table: "echeancier",
                column: "type_frais_id");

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
                name: "IX_eleve_tuteur_eleve_id_tuteur_id",
                table: "eleve_tuteur",
                columns: new[] { "eleve_id", "tuteur_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_eleve_tuteur_etablissement_id",
                table: "eleve_tuteur",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_eleve_tuteur_tuteur_id",
                table: "eleve_tuteur",
                column: "tuteur_id");

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_etablissement_id_actif",
                table: "enseignant",
                columns: new[] { "etablissement_id", "actif" });

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_statut_enseignant_id",
                table: "enseignant",
                column: "statut_enseignant_id");

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_matiere_enseignant_id_matiere_id",
                table: "enseignant_matiere",
                columns: new[] { "enseignant_id", "matiere_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_matiere_etablissement_id",
                table: "enseignant_matiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_enseignant_matiere_matiere_id",
                table: "enseignant_matiere",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_etablissement_pays_id",
                table: "etablissement",
                column: "pays_id");

            migrationBuilder.CreateIndex(
                name: "IX_etablissement_cycle_actif_etablissement_id_cycle",
                table: "etablissement_cycle_actif",
                columns: new[] { "etablissement_id", "cycle" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_etablissement_type_enseignement_actif_etablissement_id_type_enseignement",
                table: "etablissement_type_enseignement_actif",
                columns: new[] { "etablissement_id", "type_enseignement" },
                unique: true);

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
                name: "IX_filiere_etablissement_id_type_filiere_id",
                table: "filiere",
                columns: new[] { "etablissement_id", "type_filiere_id" });

            migrationBuilder.CreateIndex(
                name: "IX_filiere_type_filiere_id",
                table: "filiere",
                column: "type_filiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_gabarit_bulletin_etablissement_id",
                table: "gabarit_bulletin",
                column: "etablissement_id",
                unique: true,
                filter: "par_defaut = true AND etablissement_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_etablissement_id_type_frais_id_periode_frais_id_secteur_type_enseignement",
                table: "grille_tarifaire",
                columns: new[] { "etablissement_id", "type_frais_id", "periode_frais_id", "secteur", "type_enseignement" },
                unique: true,
                filter: "est_supprime = false");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_periode_frais_id",
                table: "grille_tarifaire",
                column: "periode_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_grille_tarifaire_type_frais_id",
                table: "grille_tarifaire",
                column: "type_frais_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_scolaire_eleve_id",
                table: "historique_scolaire",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_scolaire_etablissement_id",
                table: "historique_scolaire",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_historique_statut_eleve_change_par",
                table: "historique_statut_eleve",
                column: "change_par");

            migrationBuilder.CreateIndex(
                name: "IX_historique_statut_eleve_eleve_id_date_changement",
                table: "historique_statut_eleve",
                columns: new[] { "eleve_id", "date_changement" });

            migrationBuilder.CreateIndex(
                name: "IX_historique_statut_eleve_etablissement_id",
                table: "historique_statut_eleve",
                column: "etablissement_id");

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
                name: "IX_journal_conflit_appareil_source_1",
                table: "journal_conflit",
                column: "appareil_source_1");

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_appareil_source_2",
                table: "journal_conflit",
                column: "appareil_source_2");

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_etablissement_id_statut",
                table: "journal_conflit",
                columns: new[] { "etablissement_id", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_conflit_resolu_par",
                table: "journal_conflit",
                column: "resolu_par");

            migrationBuilder.CreateIndex(
                name: "IX_journal_synchronisation_appareil_id",
                table: "journal_synchronisation",
                column: "appareil_id");

            migrationBuilder.CreateIndex(
                name: "IX_journal_synchronisation_etablissement_id_appareil_id",
                table: "journal_synchronisation",
                columns: new[] { "etablissement_id", "appareil_id" });

            migrationBuilder.CreateIndex(
                name: "IX_ligne_bulletin_bulletin_id",
                table: "ligne_bulletin",
                column: "bulletin_id");

            migrationBuilder.CreateIndex(
                name: "IX_ligne_bulletin_etablissement_id",
                table: "ligne_bulletin",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_ligne_bulletin_matiere_id",
                table: "ligne_bulletin",
                column: "matiere_id");

            migrationBuilder.CreateIndex(
                name: "IX_matiere_etablissement_id",
                table: "matiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_mode_paiement_etablissement_id",
                table: "mode_paiement",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_motif_absence_etablissement_id",
                table: "motif_absence",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_niveau_classe_etablissement_id_cycle",
                table: "niveau_classe",
                columns: new[] { "etablissement_id", "cycle" });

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
                name: "IX_paiement_echeancier_id",
                table: "paiement",
                column: "echeancier_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_eleve_id",
                table: "paiement",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_enregistre_par",
                table: "paiement",
                column: "enregistre_par");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_etablissement_id_eleve_id_date_paiement",
                table: "paiement",
                columns: new[] { "etablissement_id", "eleve_id", "date_paiement" });

            migrationBuilder.CreateIndex(
                name: "IX_paiement_mode_paiement_id",
                table: "paiement",
                column: "mode_paiement_id");

            migrationBuilder.CreateIndex(
                name: "IX_paiement_recu_id",
                table: "paiement",
                column: "recu_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_frais_etablissement_id",
                table: "periode_frais",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_notation_annee_scolaire_id",
                table: "periode_notation",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_periode_notation_etablissement_id_annee_scolaire_id",
                table: "periode_notation",
                columns: new[] { "etablissement_id", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_permission_module_action",
                table: "permission",
                columns: new[] { "module", "action" },
                unique: true);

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
                name: "IX_recu_eleve_id",
                table: "recu",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_recu_emis_par",
                table: "recu",
                column: "emis_par");

            migrationBuilder.CreateIndex(
                name: "IX_recu_etablissement_id_numero_recu",
                table: "recu",
                columns: new[] { "etablissement_id", "numero_recu" },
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
                name: "IX_session_examen_annee_scolaire_id",
                table: "session_examen",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_session_examen_etablissement_id_type_annee_scolaire_id",
                table: "session_examen",
                columns: new[] { "etablissement_id", "type", "annee_scolaire_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stage_annee_scolaire_id",
                table: "stage",
                column: "annee_scolaire_id");

            migrationBuilder.CreateIndex(
                name: "IX_stage_classe_id",
                table: "stage",
                column: "classe_id");

            migrationBuilder.CreateIndex(
                name: "IX_stage_eleve_id",
                table: "stage",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_stage_enseignant_tuteur_id",
                table: "stage",
                column: "enseignant_tuteur_id");

            migrationBuilder.CreateIndex(
                name: "IX_stage_etablissement_id_classe_id",
                table: "stage",
                columns: new[] { "etablissement_id", "classe_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stage_etablissement_id_eleve_id",
                table: "stage",
                columns: new[] { "etablissement_id", "eleve_id" });

            migrationBuilder.CreateIndex(
                name: "IX_statut_eleve_etablissement_id_code",
                table: "statut_eleve",
                columns: new[] { "etablissement_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_statut_enseignant_etablissement_id_code",
                table: "statut_enseignant",
                columns: new[] { "etablissement_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_synthese_bulletin_bulletin_id",
                table: "synthese_bulletin",
                column: "bulletin_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_synthese_bulletin_etablissement_id",
                table: "synthese_bulletin",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_financiere_eleve_eleve_id",
                table: "synthese_financiere_eleve",
                column: "eleve_id");

            migrationBuilder.CreateIndex(
                name: "IX_synthese_financiere_eleve_etablissement_id_eleve_id",
                table: "synthese_financiere_eleve",
                columns: new[] { "etablissement_id", "eleve_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_synthese_financiere_eleve_etablissement_id_statut_paiement",
                table: "synthese_financiere_eleve",
                columns: new[] { "etablissement_id", "statut_paiement" });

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
                name: "IX_tuteur_etablissement_id_telephone_principal",
                table: "tuteur",
                columns: new[] { "etablissement_id", "telephone_principal" });

            migrationBuilder.CreateIndex(
                name: "IX_type_document_etablissement_id",
                table: "type_document",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_evaluation_etablissement_id",
                table: "type_evaluation",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_filiere_etablissement_id",
                table: "type_filiere",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_frais_etablissement_id",
                table: "type_frais",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_incident_etablissement_id",
                table: "type_incident",
                column: "etablissement_id");

            migrationBuilder.CreateIndex(
                name: "IX_type_sanction_etablissement_id",
                table: "type_sanction",
                column: "etablissement_id");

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
                name: "affectation_enseignant");

            migrationBuilder.DropTable(
                name: "alerte_absence");

            migrationBuilder.DropTable(
                name: "autorisation_sortie");

            migrationBuilder.DropTable(
                name: "bareme_notation");

            migrationBuilder.DropTable(
                name: "candidat_examen");

            migrationBuilder.DropTable(
                name: "changement_sortant");

            migrationBuilder.DropTable(
                name: "coefficient_matiere");

            migrationBuilder.DropTable(
                name: "creneau_edt");

            migrationBuilder.DropTable(
                name: "document_eleve");

            migrationBuilder.DropTable(
                name: "document_genere");

            migrationBuilder.DropTable(
                name: "eleve_tuteur");

            migrationBuilder.DropTable(
                name: "enseignant_matiere");

            migrationBuilder.DropTable(
                name: "etablissement_cycle_actif");

            migrationBuilder.DropTable(
                name: "etablissement_type_enseignement_actif");

            migrationBuilder.DropTable(
                name: "gabarit_bulletin");

            migrationBuilder.DropTable(
                name: "grille_tarifaire");

            migrationBuilder.DropTable(
                name: "historique_scolaire");

            migrationBuilder.DropTable(
                name: "historique_statut_eleve");

            migrationBuilder.DropTable(
                name: "journal_audit");

            migrationBuilder.DropTable(
                name: "journal_audit_notes");

            migrationBuilder.DropTable(
                name: "journal_conflit");

            migrationBuilder.DropTable(
                name: "journal_synchronisation");

            migrationBuilder.DropTable(
                name: "ligne_bulletin");

            migrationBuilder.DropTable(
                name: "paiement");

            migrationBuilder.DropTable(
                name: "parametre_local");

            migrationBuilder.DropTable(
                name: "presence");

            migrationBuilder.DropTable(
                name: "role_permission");

            migrationBuilder.DropTable(
                name: "sanction");

            migrationBuilder.DropTable(
                name: "session_authentification_locale");

            migrationBuilder.DropTable(
                name: "stage");

            migrationBuilder.DropTable(
                name: "synthese_bulletin");

            migrationBuilder.DropTable(
                name: "synthese_financiere_eleve");

            migrationBuilder.DropTable(
                name: "synthese_periode_eleve");

            migrationBuilder.DropTable(
                name: "utilisateur_role");

            migrationBuilder.DropTable(
                name: "session_examen");

            migrationBuilder.DropTable(
                name: "type_document");

            migrationBuilder.DropTable(
                name: "tuteur");

            migrationBuilder.DropTable(
                name: "note");

            migrationBuilder.DropTable(
                name: "appareil");

            migrationBuilder.DropTable(
                name: "echeancier");

            migrationBuilder.DropTable(
                name: "mode_paiement");

            migrationBuilder.DropTable(
                name: "recu");

            migrationBuilder.DropTable(
                name: "motif_absence");

            migrationBuilder.DropTable(
                name: "permission");

            migrationBuilder.DropTable(
                name: "incident_disciplinaire");

            migrationBuilder.DropTable(
                name: "type_sanction");

            migrationBuilder.DropTable(
                name: "bulletin");

            migrationBuilder.DropTable(
                name: "role");

            migrationBuilder.DropTable(
                name: "evaluation");

            migrationBuilder.DropTable(
                name: "periode_frais");

            migrationBuilder.DropTable(
                name: "type_frais");

            migrationBuilder.DropTable(
                name: "type_incident");

            migrationBuilder.DropTable(
                name: "inscription");

            migrationBuilder.DropTable(
                name: "enseignant");

            migrationBuilder.DropTable(
                name: "matiere");

            migrationBuilder.DropTable(
                name: "periode_notation");

            migrationBuilder.DropTable(
                name: "type_evaluation");

            migrationBuilder.DropTable(
                name: "classe");

            migrationBuilder.DropTable(
                name: "eleve");

            migrationBuilder.DropTable(
                name: "utilisateur");

            migrationBuilder.DropTable(
                name: "statut_enseignant");

            migrationBuilder.DropTable(
                name: "annee_scolaire");

            migrationBuilder.DropTable(
                name: "filiere");

            migrationBuilder.DropTable(
                name: "niveau_classe");

            migrationBuilder.DropTable(
                name: "statut_eleve");

            migrationBuilder.DropTable(
                name: "type_filiere");

            migrationBuilder.DropTable(
                name: "etablissement");

            migrationBuilder.DropTable(
                name: "Pays");
        }
    }
}
