using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Évolution du schéma de la base SQLite locale, versionnée par
/// PRAGMA user_version. EnsureCreated ne modifie jamais un fichier existant :
/// ces étapes rattrapent les bases créées par une version antérieure.
/// Une base neuve et une base ancienne valent toutes deux user_version = 0,
/// donc chaque étape est idempotente (elle teste l'existant avant d'agir).
/// </summary>
public static class MigrationsLocales
{
    /// <summary>Étapes ordonnées ; ajouter la suivante ici sans toucher au mécanisme.
    /// Le 2e paramètre (scriptCreation) est le résultat de
    /// contexte.Database.GenerateCreateScript() sur le modèle courant, calculé
    /// une seule fois par Appliquer et transmis à toutes les étapes — Etape1 et
    /// Etape2 l'ignorent, les étapes qui créent une table absente (ex. Etape3)
    /// s'en servent via CreerTableSiAbsente.</summary>
    private static readonly IReadOnlyList<(int Version, Action<DbConnection, string> Etape)> Etapes = new (int, Action<DbConnection, string>)[]
    {
        (1, Etape1),
        (2, Etape2),
        (3, Etape3),
        (4, Etape4),
        (5, Etape5),
        (6, Etape6),
        (7, Etape7),
        (8, Etape8),
        (9, Etape9),
        (10, Etape10),
        (11, Etape11),
        (12, Etape12),
        (13, Etape13),
        (14, Etape14),
        (15, Etape15),
        (16, Etape16),
        (17, Etape17),
        (18, Etape18),
        (19, Etape19),
        (20, Etape20),
    };

    public static int DerniereVersion => Etapes[^1].Version;

    public static void Appliquer(GenieSoftLocalDbContext contexte)
    {
        var connexion = contexte.Database.GetDbConnection();
        var ouverteIci = connexion.State != System.Data.ConnectionState.Open;
        if (ouverteIci)
        {
            connexion.Open();
        }

        try
        {
            // Pré-contrôle hors verrou : OuvrirBaseParDefaut est appelé à
            // chaque action de l'interface et à chaque cycle de synchro, alors
            // que le schéma est déjà à jour dans l'immense majorité des cas.
            // Une simple lecture de PRAGMA user_version (aucun verrou
            // d'écriture) évite alors de disputer le verrou RESERVED à la
            // boucle de synchro. Ce n'est qu'un raccourci : dès qu'une étape
            // peut rester à appliquer, on repasse par le verrou ci-dessous et
            // par la relecture de la version DANS le verrou, qui reste seule
            // garante qu'une étape n'est jamais appliquée deux fois.
            if (Convert.ToInt32(Scalaire(connexion, "PRAGMA user_version")) >= DerniereVersion)
            {
                return;
            }

            // Lecture pure du modèle courant (pas besoin de la connexion ouverte
            // ci-dessus) : coûteux à générer, calculé une seule fois même si
            // plusieurs étapes en ont besoin.
            var scriptCreation = contexte.Database.GenerateCreateScript();

            // Verrou d'écriture AVANT de lire la version : l'interface et la
            // boucle de synchro peuvent ouvrir la base en même temps ; le
            // second attend puis relit une version déjà à jour.
            Executer(connexion, "BEGIN IMMEDIATE");
            try
            {
                var versionActuelle = Convert.ToInt32(Scalaire(connexion, "PRAGMA user_version"));
                foreach (var (version, etape) in Etapes)
                {
                    if (version <= versionActuelle)
                    {
                        continue;
                    }

                    etape(connexion, scriptCreation);
                    // PRAGMA n'accepte pas de paramètre ; la version est un entier interne.
                    Executer(connexion, $"PRAGMA user_version = {version}");
                }

                Executer(connexion, "COMMIT");
            }
            catch
            {
                try
                {
                    Executer(connexion, "ROLLBACK");
                }
                catch (DbException)
                {
                    // La transaction a pu être déjà terminée ; on relève l'erreur d'origine.
                }

                throw;
            }
        }
        finally
        {
            if (ouverteIci)
            {
                connexion.Close();
            }
        }
    }

    private static void Etape1(DbConnection cx, string scriptCreation)
    {
        AjouterColonneSiAbsente(cx, "changement_sortant", "NbTentatives", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsente(cx, "changement_sortant", "DerniereErreur", "TEXT NULL");
        AjouterColonneSiAbsente(cx, "changement_sortant", "EnQuarantaine", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsente(cx, "changement_sortant", "DateQuarantaine", "TEXT NULL");
        Executer(cx, "CREATE TABLE IF NOT EXISTS \"parametre_local\" (\"Cle\" TEXT NOT NULL CONSTRAINT \"PK_parametre_local\" PRIMARY KEY, \"Valeur\" TEXT NOT NULL)");
        Executer(cx, "CREATE INDEX IF NOT EXISTS \"IX_changement_sortant_EstEnvoye_EnQuarantaine\" ON \"changement_sortant\" (\"EstEnvoye\", \"EnQuarantaine\")");
    }

    private static void Etape2(DbConnection cx, string scriptCreation)
    {
        // Une base sans table utilisateur (pas encore créée) sera complète à sa création.
        var tableExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'utilisateur'")) > 0;
        if (tableExiste)
        {
            AjouterColonneSiAbsente(cx, "utilisateur", "doit_changer_mot_de_passe", "INTEGER NOT NULL DEFAULT 0");
        }
    }

    /// <summary>Stage rejoint la synchronisation (Tâche 2) : une base locale créée
    /// avant cette étape n'a jamais eu de table stage (EnsureCreated() ne modifie
    /// jamais un fichier existant). CreerTableSiAbsente la crée alors depuis le
    /// script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape3(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "stage");
    }

    /// <summary>EtablissementTypeEnseignementActif rejoint la synchronisation
    /// (Tâche 5) : une base locale créée avant cette étape n'a jamais eu de
    /// table etablissement_type_enseignement_actif (EnsureCreated() ne modifie
    /// jamais un fichier existant). CreerTableSiAbsente la crée alors depuis le
    /// script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape4(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "etablissement_type_enseignement_actif");
    }

    /// <summary>GrilleTarifaire rejoint la synchronisation (Tâche 6) : une base locale
    /// créée avant cette étape n'a jamais eu de table grille_tarifaire (EnsureCreated()
    /// ne modifie jamais un fichier existant). CreerTableSiAbsente la crée alors depuis
    /// le script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape5(DbConnection cx, string scriptCreation)
    {
        // Travail 12c : annee_scolaire_id et son index sont posés par la migration RattachementAnneeFinances.
        CreerTableSiAbsente(cx, scriptCreation, "grille_tarifaire", RetirerColonnes("annee_scolaire_id"),
            indexesAIgnorer: ["IX_grille_tarifaire_etablissement_id_annee_scolaire_id"]);
    }

    /// <summary>Etablissement rejoint la synchronisation (Tâche 7, cas particulier :
    /// l'entité EST l'établissement, une seule ligne). Une base locale créée avant
    /// cette étape n'a jamais eu de table etablissement (EnsureCreated() ne modifie
    /// jamais un fichier existant). CreerTableSiAbsente la crée alors depuis le
    /// script généré par le modèle courant, colonnes de synchro incluses.</summary>
    private static void Etape6(DbConnection cx, string scriptCreation)
    {
        // Sans les colonnes posées par des migrations postérieures : chacune les ajoute elle-même (même raison qu'Etape17, RAPPORT.md §128),
        // index compris : CodeCourtCarteScolaire (§231) pose celui du code d'école.
        CreerTableSiAbsente(cx, scriptCreation, "etablissement", RetirerColonnes(ColonnesPosterieuresEtablissement),
            indexesAIgnorer: ["IX_etablissement_code_ecole_carte"]);
    }

    /// <summary>Colonnes ajoutées à "etablissement" après InitialCreate par une migration qui les pose elle-même :
    /// AjoutReferentielPaysEtMentionsOfficielles (RAPPORT.md §127.10), AjoutCarteScolaire (couleur de la carte, §129), puis AjoutVisuelOfficiel
    /// (signature numérique sur la carte, lot 4), AjoutCleVerificationCarte (lot 6), AjoutReglesAcademiquesEtMatricules (§139), NoteConduiteParDefaut (2026-11-06).</summary>
    private static readonly string[] ColonnesPosterieuresEtablissement =
    [
        "nom_pays", "couleurs_drapeau", "regions_pays", "libelle_direction_regionale_pays", "intitule_etat", "devise_nationale",
        "ministere_general", "ministere_professionnel", "direction_regionale", "couleur_carte", "signature_numerique_carte",
        "cle_verification_carte",
        "code_ecole_carte",
        "matricule_annee", "matricule_automatique_verrouille", "matricule_chiffres", "matricule_numero_depart", "matricule_prefixe",
        "matricule_remise_annuelle",
        "note_conduite_par_defaut",
        "coefficient_conduite",
        "emploi_du_temps_hebdomadaire",
    ];

    /// <summary>SessionExamen et CandidatExamen rejoignent la synchronisation
    /// (Tâche 8, relation maître-détail comme Paiement/Recu) : une base locale
    /// créée avant cette étape n'a jamais eu ces deux tables (EnsureCreated()
    /// ne modifie jamais un fichier existant). CreerTableSiAbsente les crée
    /// alors depuis le script généré par le modèle courant, colonnes de
    /// synchro incluses — une fois par table.</summary>
    private static void Etape7(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "session_examen");
        CreerTableSiAbsente(cx, scriptCreation, "candidat_examen");
    }

    /// <summary>RAPPORT.md §39 : Eleve gagne 3 colonnes (lieu de naissance,
    /// établissement précédent, photo) et StatutEleve gagne
    /// compte_comme_actif + un index unique (etablissement_id, code) qui
    /// remplace l'ancien index simple sur etablissement_id — une base locale
    /// créée avant cette étape n'a aucune des deux (EnsureCreated() ne
    /// modifie jamais un fichier existant). Sans ce rattrapage, toute requête
    /// EF sur "statut_eleve" (qui projette systématiquement
    /// compte_comme_actif) échoue avec "no such column" — exception qui ne
    /// remonte nulle part puisque ElevesNouveauViewModel appelle
    /// ChargerStatutsAsync() sans l'attendre (tâche jetée, "_ ="), d'où un
    /// menu Statut silencieusement vide plutôt qu'un plantage visible.</summary>
    private static void Etape8(DbConnection cx, string scriptCreation)
    {
        // Même garde qu'Etape2 : une base sans ces tables (pas encore créées,
        // ou représentant un état antérieur à leur introduction) sera
        // complète à sa création — AjouterColonneSiAbsente suppose la table
        // existante et échouerait sinon avec "no such table".
        var eleveExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'eleve' COLLATE NOCASE")) > 0;
        if (eleveExiste)
        {
            AjouterColonneSiAbsente(cx, "eleve", "lieu_naissance", "TEXT NULL");
            AjouterColonneSiAbsente(cx, "eleve", "etablissement_precedent", "TEXT NULL");
            AjouterColonneSiAbsente(cx, "eleve", "photo_nom_fichier", "TEXT NULL");
        }

        var statutEleveExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'statut_eleve' COLLATE NOCASE")) > 0;
        if (statutEleveExiste)
        {
            AjouterColonneSiAbsente(cx, "statut_eleve", "compte_comme_actif", "INTEGER NOT NULL DEFAULT 1");

            Executer(cx, "DROP INDEX IF EXISTS \"IX_statut_eleve_etablissement_id\"");
            try
            {
                Executer(cx, "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_statut_eleve_etablissement_id_code\" ON \"statut_eleve\" (\"etablissement_id\", \"code\")");
            }
            catch (DbException)
            {
                // Une base locale peut déjà porter, depuis avant ce correctif,
                // des doublons (etablissement_id, code) — exactement le défaut
                // d'origine que cet index corrige. L'unicité réelle est de toute
                // façon appliquée côté serveur (409 générique,
                // GestionnaireExceptionsGlobalMiddleware) : on ne bloque pas le
                // démarrage de l'application pour un doublon local préexistant.
            }
        }
    }

    /// <summary>Bug latent trouvé le 2026-10-07 (audit dédié, second passage sur Finances) :
    /// mode_paiement/type_frais/periode_frais/echeancier/paiement/recu sont créées
    /// exclusivement par le Up() d'InitialCreate — jamais par une étape de ce pont. Tant
    /// qu'aucune migration postérieure à InitialCreate ne touchait l'une de ces 6 tables,
    /// MarquerInitialCreateCommeDejaAppliquee (GenieSoftLocalDbContext) masquait le trou :
    /// il marque InitialCreate "déjà appliquée" SANS rejouer son DDL, en confiant à ce pont
    /// la charge de l'avoir déjà posé — ce qu'il ne faisait pas pour ces 6 tables. La toute
    /// première migration à altérer l'une d'elles après ce point (AjoutReductionEcheancier,
    /// qui ajoute des colonnes à "echeancier") l'a fait éclater : "no such table: echeancier"
    /// sur toute base réellement ancienne (créée avant l'introduction de ce pont EF) passée
    /// par MigrerOuCreer.
    ///
    /// 5 des 6 tables se rattrapent sans risque via CreerTableSiAbsente(scriptCreation)
    /// (modèle courant), exactement comme les étapes 3-8 ci-dessus : aucune migration
    /// postérieure à InitialCreate ne les retouche. "echeancier" est la seule exception —
    /// AjoutReductionEcheancier lui ajoute montant_reduction/motif_reduction — et recréer sa
    /// forme COURANTE ferait donc planter le Migrate() qui suit : "duplicate column name:
    /// montant_reduction" (tenté puis corrigé en écrivant ce correctif). RetirerColonnesDeReduction
    /// retire ces 2 colonnes du CREATE TABLE généré avant de l'exécuter, pour que Migrate()
    /// les pose ensuite normalement via AjoutReductionEcheancier — une seule fois, exactement
    /// comme sur une base qui n'a jamais eu besoin de ce pont.
    ///
    /// Ordre des 6 appels : suit leurs dépendances, sans que SQLite l'exige réellement (les
    /// clauses FK d'un CREATE TABLE ne sont jamais vérifiées à la création, seulement aux
    /// écritures ultérieures).</summary>
    private static void Etape9(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "mode_paiement");
        CreerTableSiAbsente(cx, scriptCreation, "type_frais");
        CreerTableSiAbsente(cx, scriptCreation, "periode_frais");
        CreerTableSiAbsente(cx, scriptCreation, "echeancier", RetirerColonnesDeReduction,
            indexesAIgnorer: ["IX_echeancier_etablissement_id_annee_scolaire_id", // posé par EcheancierAnneeScolaire
                "ux_echeancier_frais_actif"]); // posé par EcheancierUniqueFraisActif (Finances, Travail 1a)
        CreerTableSiAbsente(cx, scriptCreation, "paiement");
        CreerTableSiAbsente(cx, scriptCreation, "recu");
    }

    /// <summary>Retire les colonnes montant_reduction/motif_reduction (posées par la
    /// migration AjoutReductionEcheancier, postérieure à InitialCreate) du CREATE TABLE
    /// "echeancier" généré depuis le modèle courant — voir le commentaire de tête d'Etape9.
    /// Chaque colonne du script généré occupe sa propre ligne indentée, terminée par sa
    /// propre virgule (vérifié empiriquement, même type de constat que celui déjà posé sur
    /// CreerTableSiAbsente/CreerTableSiAbsente ci-dessous pour le séparateur entre
    /// instructions) : les retirer entièrement laisse une liste de colonnes toujours valide,
    /// sans virgule orpheline, qu'elles soient au milieu ou en bout de liste.</summary>
    private static string RetirerColonnesDeReduction(string createTableEcheancier)
    {
        var lignes = createTableEcheancier.Split('\n');
        var lignesGardees = lignes.Where(ligne =>
            !ligne.TrimStart().StartsWith("\"montant_reduction\"", StringComparison.Ordinal) &&
            !ligne.TrimStart().StartsWith("\"motif_reduction\"", StringComparison.Ordinal) &&
            // posée ensuite par EcheancierAnneeScolaire (RAPPORT §153), même raison
            !ligne.TrimStart().StartsWith("\"annee_scolaire_id\"", StringComparison.Ordinal) &&
            // posées ensuite par FinancesEtatsEcheancesRemboursements (RAPPORT §166), même raison
            !new[] { "pourcentage_reduction", "etat", "motif_etat", "etat_change_le", "etat_change_par" }
                .Any(c => ligne.TrimStart().StartsWith("\"" + c + "\"", StringComparison.Ordinal)));

        return string.Join('\n', lignesGardees);
    }

    /// <summary>Même bug latent qu'Etape9, trouvé en l'écrivant (audit Documents, 2026-10-07) :
    /// "permission"/"role"/"role_permission" sont elles aussi créées exclusivement par le Up()
    /// d'InitialCreate (HasData), jamais par une étape de ce pont. Plusieurs migrations postérieures
    /// à InitialCreate leur ajoutaient déjà des lignes (AjoutPermissionsArchiverTypeEtPeriodeFrais,
    /// AjoutPermissionArchiverModePaiement, AjoutPermissionSupprimerDocumentGenere,
    /// AjoutRolesSystemeRbac — cette dernière la première à toucher "role" lui-même, jusqu'ici
    /// jamais retouchée depuis InitialCreate) — cette étape couvre donc tous ces cas, pas seulement
    /// le plus récent.
    ///
    /// Contrairement à Etape9, CreerTableSiAbsente ne rejoue ici QUE le CREATE TABLE (jamais les
    /// INSERT de seed HasData, par conception — voir sa doc) : une base vraiment ancienne rattrapée
    /// récupère donc ces trois tables vides, pas le rôle Administrateur ni les ~160 permissions/
    /// role_permissions d'origine. Pas de plantage pour autant (le but de cette étape) et pas
    /// d'impasse durable : Permission/Role/RolePermission portent ConfigurerColonnesSynchronisation()
    /// comme le reste du modèle, donc le prochain cycle de synchro en arrière-plan les retire du
    /// serveur et comble le trou — même logique de "vide puis réconcilié" que mode_paiement/
    /// type_frais/periode_frais/paiement/recu dans Etape9, qui ne portent eux aucune donnée de seed
    /// à perdre.</summary>
    private static void Etape10(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "permission");
        CreerTableSiAbsente(cx, scriptCreation, "role");
        CreerTableSiAbsente(cx, scriptCreation, "role_permission");
    }

    /// <summary>Bug latent trouvé le 2026-10-12 (audit dédié, "creuse loin pour qu'on voit") :
    /// Classe.Salle (colonne "salle") a été ajoutée au modèle le 2026-09-20 (commit 84c5f9b,
    /// migration serveur 20260919234531_AjoutSalleClasseEtPermissionModification) alors que le
    /// client utilisait encore EnsureCreated()+ce pont (le passage aux vraies migrations EF côté
    /// client n'arrive que le 2026-10-02) — aucune étape de ce pont n'a jamais posé cette colonne.
    /// Comme "salle" est née directement dans l'InitialCreate du client (2026-10-04), et non dans
    /// une migration postérieure, MarquerInitialCreateCommeDejaAppliquee (GenieSoftLocalDbContext)
    /// masque le trou pour toute base locale déjà existante avant cette étape : elle marque
    /// InitialCreate "déjà appliquée" sans rejouer son DDL, en confiant à ce pont la charge de
    /// l'avoir déjà posée — ce qu'il ne faisait pas pour "classe". Toute requête EF sur "classe"
    /// (qui projette systématiquement Salle, aucune des méthodes de LocalClasseRepository ne
    /// restreint ses colonnes) échoue alors avec "no such column: c.salle".</summary>
    private static void Etape11(DbConnection cx, string scriptCreation)
    {
        // Même garde qu'Etape2 : une base sans cette table (pas encore créée, ou
        // représentant un état antérieur à son introduction) sera complète à sa
        // création — AjouterColonneSiAbsente suppose la table existante et
        // échouerait sinon avec "no such table".
        var classeExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'classe' COLLATE NOCASE")) > 0;
        if (classeExiste)
        {
            AjouterColonneSiAbsente(cx, "classe", "salle", "TEXT NULL");
        }
    }

    /// <summary>Même bug latent qu'Etape11, trouvé le même jour : l'index unique
    /// (etablissement_id, code) sur StatutEnseignant a été ajouté au modèle le 2026-10-04
    /// (commit 546103b, migration serveur AjoutEmailEnseignantEnseignantMatiereEtIndexStatutEnseignant,
    /// qui remplace l'ancien index simple IX_statut_enseignant_etablissement_id par l'unique
    /// IX_statut_enseignant_etablissement_id_code) — même correctif et même mécanisme qu'Etape8 pour
    /// StatutEleve, jamais fait pour StatutEnseignant. Sans ce rattrapage, un second INSERT avec le
    /// même (etablissement_id, code) sur une base locale antérieure à cette date est accepté sans
    /// erreur au lieu d'être refusé par la contrainte d'unicité.</summary>
    private static void Etape12(DbConnection cx, string scriptCreation)
    {
        var statutEnseignantExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'statut_enseignant' COLLATE NOCASE")) > 0;
        if (statutEnseignantExiste)
        {
            Executer(cx, "DROP INDEX IF EXISTS \"IX_statut_enseignant_etablissement_id\"");
            try
            {
                Executer(cx, "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_statut_enseignant_etablissement_id_code\" ON \"statut_enseignant\" (\"etablissement_id\", \"code\")");
            }
            catch (DbException)
            {
                // Même raisonnement qu'Etape8 : une base locale peut déjà porter, depuis avant
                // ce correctif, des doublons (etablissement_id, code) — exactement le défaut
                // d'origine que cet index corrige. L'unicité réelle est de toute façon appliquée
                // côté serveur (409 générique, GestionnaireExceptionsGlobalMiddleware) : on ne
                // bloque pas le démarrage de l'application pour un doublon local préexistant.
            }
        }
    }

    /// <summary>Même bug latent qu'Etape11, trouvé en balayant les migrations serveur
    /// antérieures à l'InitialCreate du client (2026-10-12, "creuse loin pour qu'on voit") :
    /// Enseignant.Email a été ajouté au modèle le 2026-10-04 (commit 546103b, même migration
    /// serveur que l'index de StatutEnseignant, AjoutEmailEnseignantEnseignantMatiereEtIndexStatutEnseignant)
    /// alors que le client utilisait encore EnsureCreated()+ce pont — aucune étape de ce pont n'a
    /// jamais posé cette colonne. "enseignant" est une table cliente ancienne (DbSet présent
    /// depuis le 2026-09-16, commit 87ce4dd), donc exposée au même trou que "classe"/"salle".</summary>
    private static void Etape13(DbConnection cx, string scriptCreation)
    {
        var enseignantExiste = Convert.ToInt64(Scalaire(cx,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'enseignant' COLLATE NOCASE")) > 0;
        if (enseignantExiste)
        {
            AjouterColonneSiAbsente(cx, "enseignant", "email", "TEXT NULL");
        }
    }

    /// <summary>Même bug latent qu'Etape9/10 (table jamais créée par ce pont, uniquement par le
    /// Up() d'InitialCreate), trouvé le même jour qu'Etape13 : EnseignantMatiere est née le
    /// 2026-10-04 dans la même migration serveur que l'email d'Enseignant et l'index de
    /// StatutEnseignant, mais comme "enseignant_matiere" est une table entièrement NOUVELLE
    /// (jamais présente avant sur le client), c'est CreerTableSiAbsente(scriptCreation) qui
    /// convient, comme pour session_examen/candidat_examen (Etape7).</summary>
    private static void Etape14(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "enseignant_matiere");
    }

    /// <summary>Découvert en implémentant AjoutEmpreinteSecondaireAppareil (Task 13, licence
    /// appareil, 2026-10-13) : aucune Étape ne crée jamais la table appareil — seule
    /// InitialCreate (2026-10-04) le fait, exactement le même bug latent qu'Etape14 pour
    /// enseignant_matiere. Une base VRAIMENT ancienne, antérieure à InitialCreate et jamais
    /// rattrapée depuis, se retrouve donc sans table appareil du tout au moment où les
    /// migrations réelles postérieures à InitialCreate (dont AjoutLicenceAppareil et
    /// AjoutEmpreinteSecondaireAppareil, qui lui ajoutent des colonnes) sont rejouées par le
    /// Migrate() qui suit MigrationsLocales.Appliquer — "no such table: appareil".
    /// CreerTableSiAbsente la crée alors depuis le modèle COURANT (donc déjà avec toutes les
    /// colonnes de licence), même patron qu'Etape3/Etape4/Etape6/Etape14.</summary>
    private static void Etape15(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "appareil");
    }

    /// <summary>Même bug latent qu'Etape10, trouvé en implémentant
    /// AjoutGabaritBulletinIdFk (Point 2 de l'audit, lot 1 — rendu de bulletin piloté par
    /// gabarit, 2026-10-19) : "gabarit_bulletin"/"bulletin"/"ligne_bulletin"/"synthese_bulletin"
    /// sont elles aussi créées exclusivement par le Up() d'InitialCreate (HasData pour
    /// gabarit_bulletin), jamais par une étape de ce pont — sans conséquence jusqu'ici puisqu'aucune
    /// migration postérieure à InitialCreate ne les retouchait, jusqu'à celle-ci : la paire
    /// AjoutGabaritBulletinIdEtGabaritsSystemeBulletin (colonne + seed) / AjoutGabaritBulletinIdFk
    /// (FK + index, dans une migration séparée — voir BulletinConfiguration.cs) ajoute
    /// gabarit_bulletin_id à "bulletin", ce qui aurait fait échouer le Migrate() qui suit avec
    /// "no such table: bulletin" sur une base vraiment ancienne, jamais rattrapée. "bulletin" a
    /// donc besoin du même traitement qu'"echeancier" dans Etape9 (RetirerColonneGabaritBulletinId,
    /// même raison : une colonne posée par une migration postérieure à InitialCreate doit rester
    /// absente de la table recréée ici, pour que cette migration puisse encore légitimement
    /// l'ajouter elle-même sans "duplicate column name").
    ///
    /// Les 3 autres tables de bulletin, jamais retouchées depuis InitialCreate, se rattrapent sans
    /// risque via CreerTableSiAbsente(scriptCreation) seul — même "vide puis réconcilié" qu'Etape10
    /// pour permission/role/role_permission.
    ///
    /// "classe"/"utilisateur"/"inscription"/"periode_notation" (découvert en testant cette étape
    /// contre une base n'ayant RÉELLEMENT plus aucune de ces 4 tables) : "bulletin" porte une
    /// contrainte FOREIGN KEY vers chacune d'elles. AjoutGabaritBulletinIdFk force un rebuild de
    /// table (CREATE TABLE "ef_temp_bulletin" avec TOUTES ses FK, INSERT INTO ... SELECT FROM
    /// "bulletin", DROP, RENAME — seule façon pour SQLite d'ajouter une FK à une table existante).
    /// Database.Migrate() exécute ce rebuild avec PRAGMA foreign_keys=1 effectivement actif (le
    /// PRAGMA foreign_keys=0 qu'émet EF Core juste avant est un no-op silencieux ici — SQLite
    /// refuse de (dés)activer ce pragma au milieu d'une transaction, et Migrate() exécute TOUTES
    /// les migrations en attente dans une seule transaction — EF journalise seulement un
    /// RelationalEventId.NonTransactionalMigrationOperationWarning, il ne fait pas échouer la
    /// migration pour autant). Avec foreign_keys=1, SQLite refuse de créer/reconstruire une table
    /// dont une contrainte FOREIGN KEY référence une table qui n'existe pas encore :
    /// "no such table: main.utilisateur" (constaté empiriquement, pas une hypothèse). Ces 4
    /// tables doivent donc exister avant la reconstruction de "bulletin" — même "vide puis
    /// réconcilié" que les autres : aucune migration postérieure à InitialCreate ne les retouche
    /// (vérifié), CreerTableSiAbsente(scriptCreation) seul suffit, sans transform.</summary>
    private static void Etape16(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "classe");
        CreerTableSiAbsente(cx, scriptCreation, "utilisateur", RetirerColonnes("tampon_securite", "mot_de_passe_temporaire_expire_le", "reinitialise_par_support_le", "est_administrateur_principal"));
        CreerTableSiAbsente(cx, scriptCreation, "inscription");
        CreerTableSiAbsente(cx, scriptCreation, "periode_notation");
        CreerTableSiAbsente(cx, scriptCreation, "gabarit_bulletin", RetirerColonnes("definition", "version", "famille_id", "archive"));
        CreerTableSiAbsente(cx, scriptCreation, "bulletin", RetirerColonneGabaritBulletinId, indexesAIgnorer: ["IX_bulletin_gabarit_bulletin_id"]);
        CreerTableSiAbsente(cx, scriptCreation, "ligne_bulletin");
        CreerTableSiAbsente(cx, scriptCreation, "synthese_bulletin");
    }

    /// <summary>Lot 2 du §114 (modèles de bulletin, catégories d'évaluation, ordre des matières, RAPPORT.md §119) : la migration
    /// AjoutModelesBulletinEtCategories ajoute des colonnes à "matiere" et "type_evaluation". Comme pour "bulletin" (Etape16), une base
    /// très ancienne peut ne pas avoir ces tables du tout : elles sont créées ici SANS ces colonnes, que la migration pose ensuite
    /// une seule fois (les créer avec, depuis le modèle courant, ferait échouer son AddColumn : « duplicate column name »).
    /// "niveau_classe" n'est pas traitée ici : elle n'a jamais manqué entièrement (voir
    /// Fichier_ancien_en_retard_est_rattrape_puis_adopte), seulement certaines colonnes récentes.</summary>
    private static void Etape17(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "matiere", RetirerColonnes("ordre_bulletin", "groupe_bulletin", "nature"));
        CreerTableSiAbsente(cx, scriptCreation, "type_evaluation", RetirerColonnes("categorie"));
    }

    /// <summary>Référentiel des pays (RAPPORT.md §127.10, §128) : la migration AjoutReferentielPaysEtMentionsOfficielles ajoute des
    /// colonnes à "Pays". Une base très ancienne peut ne pas avoir cette table du tout (« no such table: Pays » à la migration) :
    /// elle est créée ici SANS ces colonnes, que la migration pose ensuite une seule fois, comme Etape17. La table reste vide sur
    /// le poste : l'établissement porte sa propre copie de la fiche du pays.</summary>
    private static void Etape18(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "Pays",
            RetirerColonnes("CouleursDrapeau", "DeviseNationale", "IntituleEtat", "LibelleDirectionRegionale", "Regions"));
    }

    /// <summary>Compte Enseignant (RAPPORT.md §143) : la migration CompteEnseignant ajoute "utilisateur_id" et son index à "enseignant".
    /// Une base très ancienne peut ne pas avoir cette table : elle est créée ici SANS cette colonne ni son index, que la migration pose
    /// ensuite une seule fois, comme Etape17. Même chose pour le numéro de carte d'identité et les années d'expérience (migration
    /// InformationsEnseignant).</summary>
    private static void Etape19(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "enseignant", RetirerColonnes("utilisateur_id", "numero_carte_identite", "annees_experience"),
            indexesAIgnorer: ["IX_enseignant_utilisateur_id"]);
    }

    /// <summary>Pièces du dossier (RAPPORT.md §159) : la migration PiecesFournies ajoute "date_fourniture" et "fourni_par" à
    /// "document_eleve" et pose le Certificat de nationalité dans "type_document". Une base très ancienne peut n'avoir aucune de ces
    /// deux tables (« no such table: document_eleve ») : elles sont créées ici, "document_eleve" SANS ces colonnes, que la migration
    /// pose ensuite une seule fois, comme Etape17. "type_document" d'abord : "document_eleve" la référence par clé étrangère.</summary>
    private static void Etape20(DbConnection cx, string scriptCreation)
    {
        CreerTableSiAbsente(cx, scriptCreation, "type_document");
        CreerTableSiAbsente(cx, scriptCreation, "document_eleve", RetirerColonnes("date_fourniture", "fourni_par"));
    }

    /// <summary>Retire du CREATE TABLE généré depuis le modèle courant les colonnes qu'une migration postérieure à InitialCreate
    /// posera elle-même (même principe que <see cref="RetirerColonnesDeReduction"/>, pour un nombre quelconque de colonnes sans
    /// contrainte dédiée : chaque colonne occupe sa propre ligne, terminée par sa virgule).</summary>
    private static Func<string, string> RetirerColonnes(params string[] colonnes) => createTable =>
        string.Join('\n', createTable.Split('\n').Where(ligne =>
            !colonnes.Any(colonne => ligne.TrimStart().StartsWith("\"" + colonne + "\"", StringComparison.Ordinal))));

    /// <summary>Retire la colonne gabarit_bulletin_id — à la fois sa définition et la contrainte
    /// FOREIGN KEY qui la référence — du CREATE TABLE "bulletin" généré depuis le modèle courant.
    /// Contrairement à RetirerColonnesDeReduction (Etape9, colonnes sans FK), gabarit_bulletin_id
    /// porte une contrainte dédiée (CONSTRAINT "FK_bulletin_gabarit_bulletin_gabarit_bulletin_id"
    /// FOREIGN KEY ("gabarit_bulletin_id") ...) sur sa propre ligne : la laisser référencer une
    /// colonne retirée produirait un CREATE TABLE invalide.</summary>
    private static string RetirerColonneGabaritBulletinId(string createTableBulletin)
    {
        var lignes = createTableBulletin.Split('\n');
        var lignesGardees = lignes.Where(ligne =>
            !ligne.TrimStart().StartsWith("\"gabarit_bulletin_id\"", StringComparison.Ordinal) &&
            !ligne.Contains("FOREIGN KEY (\"gabarit_bulletin_id\")", StringComparison.Ordinal));

        return string.Join('\n', lignesGardees);
    }

    /// <summary>Rejoue, pour UNE table donnée, les instructions DDL (CREATE
    /// TABLE et ses CREATE INDEX / CREATE UNIQUE INDEX) que
    /// contexte.Database.GenerateCreateScript() a produites pour le modèle
    /// courant en entier — réutilisable par toute étape future qui doit faire
    /// apparaître une table neuve sur une base locale déjà existante (aucun
    /// mécanisme de ce type n'existait avant la Tâche 2 ; EnsureCreated() ne
    /// crée du schéma que sur un fichier qui n'existe pas encore du tout).
    /// Format réel de GenerateCreateScript() pour SQLite, vérifié
    /// empiriquement (dump du script généré sur ce modèle) : chaque
    /// instruction DDL (CREATE TABLE, CREATE INDEX, CREATE UNIQUE INDEX) est
    /// séparée de la suivante par exactement deux lignes vides (trois "\n"
    /// consécutifs) ; les INSERT de données de seed, eux, ne sont séparés que
    /// par une seule ligne vide — sans conséquence ici puisque seules les
    /// instructions DDL nous intéressent.
    ///
    /// transformerCreateTable (ajouté par Etape9, optionnel) : appliqué SEULEMENT à
    /// l'instruction CREATE TABLE elle-même, jamais à ses CREATE INDEX — pour qu'une étape
    /// puisse recréer une table sans certaines colonnes posées par une migration postérieure
    /// à InitialCreate (voir RetirerColonnesDeReduction et le commentaire de tête d'Etape9).
    ///
    /// indexesAIgnorer (ajouté par Etape16, optionnel) : par nom, jamais rejoué — nécessaire
    /// quand la colonne retirée par transformerCreateTable porte elle-même un index dédié
    /// (CREATE INDEX séparé, jamais inline dans le CREATE TABLE contrairement aux colonnes) :
    /// sans cette exclusion, Etape16 recréerait IX_bulletin_gabarit_bulletin_id ici, puis
    /// AjoutGabaritBulletinIdEtGabaritsSystemeBulletin tenterait de le recréer une seconde fois
    /// au Migrate() qui suit — "index ... already exists". Aucune étape antérieure n'en avait
    /// besoin : RetirerColonnesDeReduction (Etape9) retire montant_reduction/motif_reduction,
    /// deux colonnes sans aucun index dédié.</summary>
    private static void CreerTableSiAbsente(
        DbConnection cx, string scriptCreation, string table, Func<string, string>? transformerCreateTable = null,
        IReadOnlyCollection<string>? indexesAIgnorer = null)
    {
        // COLLATE NOCASE : SQLite résout les noms de table sans distinction de
        // casse à la création (CREATE TABLE) — une comparaison de chaîne
        // sensible à la casse ici manquerait une table existante sous une
        // casse différente (bug réel trouvé le 2026-09-28 : une table
        // "Etablissement" pré-existante, "etablissement" en minuscules
        // partout ailleurs) et tenterait de la recréer, que SQLite refuse
        // alors avec "already exists" — pour la mauvaise raison apparente.
        var tableExiste = Convert.ToInt64(Scalaire(cx,
            $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{table}' COLLATE NOCASE")) > 0;
        if (tableExiste)
        {
            return;
        }

        var script = scriptCreation.Replace("\r\n", "\n");
        var instructions = script.Split("\n\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var instruction in instructions)
        {
            var texte = instruction.Trim();
            var estCreateTablePourCetteTable =
                texte.StartsWith("CREATE TABLE \"" + table + "\" (", StringComparison.Ordinal);
            var estIndexPourCetteTable =
                texte.StartsWith("CREATE", StringComparison.Ordinal) &&
                !texte.StartsWith("CREATE TABLE", StringComparison.Ordinal) &&
                texte.Contains("ON \"" + table + "\" (", StringComparison.Ordinal);

            if (estCreateTablePourCetteTable)
            {
                var sql = transformerCreateTable is null ? texte : transformerCreateTable(texte);
                Executer(cx, sql.TrimEnd(';'));
            }
            else if (estIndexPourCetteTable)
            {
                if (indexesAIgnorer is not null && indexesAIgnorer.Any(nom => texte.Contains("\"" + nom + "\"", StringComparison.Ordinal)))
                {
                    continue;
                }

                Executer(cx, texte.TrimEnd(';'));
            }
        }
    }

    private static void AjouterColonneSiAbsente(DbConnection cx, string table, string colonne, string definition)
    {
        var existe = Convert.ToInt64(Scalaire(cx,
            $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{colonne}'")) > 0;
        if (!existe)
        {
            Executer(cx, $"ALTER TABLE \"{table}\" ADD COLUMN \"{colonne}\" {definition}");
        }
    }

    private static void Executer(DbConnection cx, string sql)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static object? Scalaire(DbConnection cx, string sql)
    {
        using var cmd = cx.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }
}
