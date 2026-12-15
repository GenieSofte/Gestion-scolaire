using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Data;

/// <summary>
/// Base locale SQLite du client Avalonia — miroir du DbContext serveur
/// pour Eleve, les 5 entités d'authentification (Utilisateur, Role,
/// Permission, UtilisateurRole, RolePermission), les 11 entités de
/// structure scolaire (AnneeScolaire, TypeFiliere, Filiere,
/// StatutEnseignant, Enseignant, Matiere, NiveauClasse, Classe,
/// AffectationEnseignant, EtablissementCycleActif, StatutEleve) et les 15
/// entités d'élèves et vie scolaire (Inscription, Tuteur, EleveTuteur,
/// TypeDocument, DocumentEleve, HistoriqueScolaire, HistoriqueStatutEleve,
/// MotifAbsence, Presence, AutorisationSortie, AlerteAbsence, TypeIncident,
/// IncidentDisciplinaire, TypeSanction, Sanction), les 8 entités de notes
/// et évaluations (PeriodeNotation, CoefficientMatiere, BaremeNotation,
/// TypeEvaluation, Evaluation, Note, JournalAuditNotes,
/// SynthesePeriodeEleve), les 7 entités de finances (TypeFrais,
/// PeriodeFrais, ModePaiement, Echeancier, Recu, Paiement,
/// SyntheseFinanciereEleve — feuille de route de synchronisation, étape 5)
/// et les 4 entités de bulletins (GabaritBulletin, Bulletin, LigneBulletin,
/// SyntheseBulletin) et les 6 entités d'emploi du temps et diverses
/// (CreneauEdt, DocumentGenere, JournalAudit, JournalSynchronisation,
/// JournalConflit, Appareil) — ce dernier lot clôt le sous-projet de
/// généralisation du registre de synchronisation (57 entités au total).
/// Réutilise leurs configurations ET
/// HorodatageChampsInterceptor tels quels depuis GenieSoft.Persistence.Commun :
/// c'est le MÊME code de mapping et le MÊME mécanisme de suivi des
/// changements que côté serveur.
/// </summary>
public sealed class GenieSoftLocalDbContext : DbContext, IContexteSynchronisable
{
    public DbSet<ParametreLocal> ParametresLocaux => Set<ParametreLocal>();
    public DbSet<Etablissement> Etablissements => Set<Etablissement>();
    public DbSet<Eleve> Eleves => Set<Eleve>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UtilisateurRole> UtilisateurRoles => Set<UtilisateurRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<AnneeScolaire> AnneesScolaires => Set<AnneeScolaire>();
    public DbSet<TypeFiliere> TypesFilieres => Set<TypeFiliere>();
    public DbSet<Filiere> Filieres => Set<Filiere>();
    public DbSet<StatutEnseignant> StatutsEnseignants => Set<StatutEnseignant>();
    public DbSet<Enseignant> Enseignants => Set<Enseignant>();
    public DbSet<Matiere> Matieres => Set<Matiere>();
    public DbSet<NiveauClasse> NiveauxClasses => Set<NiveauClasse>();
    public DbSet<Classe> Classes => Set<Classe>();
    public DbSet<AffectationEnseignant> AffectationsEnseignants => Set<AffectationEnseignant>();
    public DbSet<EnseignantMatiere> EnseignantsMatieres => Set<EnseignantMatiere>();
    public DbSet<EtablissementCycleActif> EtablissementsCyclesActifs => Set<EtablissementCycleActif>();
    public DbSet<StatutEleve> StatutsEleves => Set<StatutEleve>();
    public DbSet<Inscription> Inscriptions => Set<Inscription>();
    public DbSet<Tuteur> Tuteurs => Set<Tuteur>();
    public DbSet<EleveTuteur> ElevesTuteurs => Set<EleveTuteur>();
    public DbSet<TypeDocument> TypesDocument => Set<TypeDocument>();
    public DbSet<DocumentEleve> DocumentsEleve => Set<DocumentEleve>();
    public DbSet<HistoriqueScolaire> HistoriquesScolaires => Set<HistoriqueScolaire>();
    public DbSet<HistoriqueStatutEleve> HistoriquesStatutsEleves => Set<HistoriqueStatutEleve>();
    public DbSet<MotifAbsence> MotifsAbsence => Set<MotifAbsence>();
    public DbSet<Presence> Presences => Set<Presence>();
    public DbSet<HistoriquePresence> HistoriquesPresence => Set<HistoriquePresence>();
    public DbSet<AutorisationSortie> AutorisationsSortie => Set<AutorisationSortie>();
    public DbSet<AlerteAbsence> AlertesAbsence => Set<AlerteAbsence>();
    public DbSet<AcceptationConditions> AcceptationsConditions => Set<AcceptationConditions>();
    public DbSet<TypeIncident> TypesIncident => Set<TypeIncident>();
    public DbSet<IncidentDisciplinaire> IncidentsDisciplinaires => Set<IncidentDisciplinaire>();
    public DbSet<TypeSanction> TypesSanction => Set<TypeSanction>();
    public DbSet<Sanction> Sanctions => Set<Sanction>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<EtablissementTypeEnseignementActif> EtablissementsTypesEnseignementActifs => Set<EtablissementTypeEnseignementActif>();
    public DbSet<PeriodeNotation> PeriodesNotation => Set<PeriodeNotation>();
    public DbSet<CoefficientMatiere> CoefficientsMatiere => Set<CoefficientMatiere>();
    public DbSet<BaremeNotation> BaremesNotation => Set<BaremeNotation>();
    public DbSet<TypeEvaluation> TypesEvaluation => Set<TypeEvaluation>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<JournalAuditNotes> JournalAuditNotes => Set<JournalAuditNotes>();
    public DbSet<SynthesePeriodeEleve> SynthesesPeriodeEleve => Set<SynthesePeriodeEleve>();
    public DbSet<TypeFrais> TypesFrais => Set<TypeFrais>();
    public DbSet<PeriodeFrais> PeriodesFrais => Set<PeriodeFrais>();
    public DbSet<ModePaiement> ModesPaiement => Set<ModePaiement>();
    public DbSet<Echeancier> Echeanciers => Set<Echeancier>();
    public DbSet<GrilleTarifaire> GrillesTarifaires => Set<GrilleTarifaire>();
    public DbSet<Recu> Recus => Set<Recu>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<CategorieDepense> CategoriesDepense => Set<CategorieDepense>();
    public DbSet<Depense> Depenses => Set<Depense>();
    public DbSet<RemunerationEnseignant> RemunerationsEnseignants => Set<RemunerationEnseignant>();
    public DbSet<SyntheseFinanciereEleve> SynthesesFinancieresEleve => Set<SyntheseFinanciereEleve>();
    public DbSet<GabaritBulletin> GabaritsBulletin => Set<GabaritBulletin>();
    public DbSet<Bulletin> Bulletins => Set<Bulletin>();
    public DbSet<LigneBulletin> LignesBulletin => Set<LigneBulletin>();
    public DbSet<SyntheseBulletin> SynthesesBulletin => Set<SyntheseBulletin>();
    public DbSet<AppreciationMatiere> AppreciationsMatiere => Set<AppreciationMatiere>();
    public DbSet<DecisionConseilClasse> DecisionsConseilClasse => Set<DecisionConseilClasse>();
    public DbSet<CarteScolaire> CartesScolaires => Set<CarteScolaire>();
    public DbSet<VisuelOfficiel> VisuelsOfficiels => Set<VisuelOfficiel>();
    public DbSet<PhotoEleve> PhotosEleves => Set<PhotoEleve>();
    public DbSet<Remboursement> Remboursements => Set<Remboursement>();
    public DbSet<EcheanceFrais> EcheancesFrais => Set<EcheanceFrais>();
    public DbSet<ClasseExclueFrais> ClassesExcluesFrais => Set<ClasseExclueFrais>();
    public DbSet<CreneauEdt> CreneauxEdt => Set<CreneauEdt>();
    public DbSet<PeriodeEdt> PeriodesEdt => Set<PeriodeEdt>();
    public DbSet<DocumentGenere> DocumentsGeneres => Set<DocumentGenere>();
    public DbSet<JournalAudit> JournauxAudit => Set<JournalAudit>();
    public DbSet<JournalSynchronisation> JournauxSynchronisation => Set<JournalSynchronisation>();
    public DbSet<JournalConflit> JournauxConflit => Set<JournalConflit>();
    public DbSet<Appareil> Appareils => Set<Appareil>();
    public DbSet<SessionExamen> SessionsExamen => Set<SessionExamen>();
    public DbSet<CandidatExamen> CandidatsExamen => Set<CandidatExamen>();
    public DbSet<ChangementSortant> ChangementsSortants => Set<ChangementSortant>();
    public DbSet<SessionAuthentificationLocale> SessionsAuthentificationLocale => Set<SessionAuthentificationLocale>();

    /// <summary>
    /// Vrai pendant que MoteurSynchronisation applique des changements reçus
    /// par pull — signale à OutboxSaveChangesInterceptor de ne PAS enfiler
    /// ces entités comme des changements sortants (elles viennent du
    /// serveur, ce n'est pas une mutation locale). Sans ce signal, une
    /// entité tout juste reçue par pull était renvoyée au serveur au
    /// prochain cycle de synchronisation, comme si le client venait de la
    /// créer lui-même.
    /// </summary>
    public bool ApplicationDistanteEnCours { get; set; }

    /// <summary>Voir IContexteSynchronisable / RAPPORT.md §83 — alimentée par
    /// MoteurSynchronisation juste après avoir fait passer une entité reçue
    /// par pull par FusionChampsHelper, puis vidée une fois la sauvegarde
    /// correspondante terminée.</summary>
    // ReferenceEqualityComparer explicite : voir GenieSoftDbContext (même raisonnement, RAPPORT.md §83).
    public ISet<EntiteBase> EntitesSynchroniseesEnCours { get; } = new HashSet<EntiteBase>(ReferenceEqualityComparer.Instance);

    public GenieSoftLocalDbContext(DbContextOptions<GenieSoftLocalDbContext> options) : base(options)
    {
    }

    /// <summary>Construit les options pour ouvrir (ou créer) la base locale
    /// au chemin de fichier donné. Désactive l'application des clés
    /// étrangères SQLite (activées par défaut par le fournisseur) : cette
    /// base locale ne porte à ce stade qu'un sous-ensemble du graphe
    /// relationnel (Eleve, les 5 entités d'authentification, les 11
    /// entités de structure scolaire, les 15 entités d'élèves et vie
    /// scolaire, les 8 entités de notes et évaluations, les 7 entités de
    /// finances, les 4 entités de bulletins et les 6 entités d'emploi du
    /// temps et diverses. Etablissement (Tâche 7, cas particulier du
    /// registre de synchronisation : l'entité EST l'établissement,
    /// une seule ligne par établissement, Id == EtablissementId partout
    /// ailleurs) rejoint désormais lui aussi ce cache local — descendu par
    /// synchro comme les autres entités listées ci-dessus, jamais créé ici
    /// (il naît côté serveur à l'amorçage). L'intégrité référentielle
    /// complète reste malgré tout la responsabilité du serveur, pas de ce
    /// cache local partiel.
    ///
    /// <paramref name="motDePasse"/> (RAPPORT.md §28) chiffre le fichier au
    /// repos via SQLCipher quand fourni — <c>null</c> (défaut) ouvre une
    /// base en clair, exactement le comportement d'avant ce chantier :
    /// c'est délibéré pour les ~46 sites de test qui appellent cette méthode
    /// directement sur des fichiers SQLite éphémères, jamais de données
    /// réelles, aucun besoin de chiffrement. Seul <see cref="OuvrirBaseParDefaut"/>
    /// (la vraie base de production) fournit un mot de passe.</summary>
    public static DbContextOptions<GenieSoftLocalDbContext> CreerOptions(string cheminFichier, string? motDePasse = null)
    {
        // Construite via SqliteConnectionStringBuilder (pas une interpolation
        // manuelle) : la clé Base64 (RAPPORT.md §28,
        // ChiffrementBaseLocale.ObtenirOuCreerCle) contient systématiquement
        // au moins un '=' de padding (32 octets % 3 == 2, donc toujours un
        // '=' final, pas un cas rare) — un caractère syntaxique dans une
        // chaîne de connexion ADO.NET. Une interpolation brute (ancien code :
        // $";Password={motDePasse}") tronque/corrompt la clé effectivement
        // utilisée à l'ouverture, différente de celle passée telle quelle à
        // ATTACH ... KEY '...' (échappée pour du SQL, pas pour ADO.NET) dans
        // ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire — cause
        // racine du "SQLite Error 26: 'file is not a database'" après
        // migration.
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = cheminFichier,
            ForeignKeys = false,
        };
        if (motDePasse is not null)
        {
            builder.Password = motDePasse;
        }

        return new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
            .UseSqlite(builder.ConnectionString)
            .Options;
    }

    /// <summary>Un seul <see cref="Lazy{T}"/> par chemin de fichier, exécuté une seule fois pour tout
    /// le processus (RAPPORT.md §81) : mesuré en conditions réelles, un appel à
    /// <see cref="MigrerOuCreer"/> coûte environ 2,8 s sur la base chiffrée de production
    /// (1,1 s même sans chiffrement — le coût vient de <c>Database.Migrate()</c> lui-même, pas de
    /// SQLCipher) alors qu'aucune migration n'est réellement en attente après le premier appel.
    /// Avant ce correctif, <see cref="OuvrirBaseParDefaut"/> — appelée à chaque méthode de chacun
    /// des ~40 Service*Local, soit 138 sites d'appel — repayait ce coût à CHAQUE clic de
    /// l'utilisateur : un écran comme le Tableau de bord, qui charge 5 à 10 sources en parallèle via
    /// Task.WhenAll, voyait ce parallélisme réduit à néant par <see cref="VerrouMigration"/> (un
    /// verrou .NET process-wide), chaque appel attendant son tour pour payer les ~2,8 s, soit
    /// 15 à 30 secondes de gel perçu comme un plantage. <see cref="Lazy{T}"/> avec
    /// <see cref="LazyThreadSafetyMode.ExecutionAndPublication"/> garantit qu'une seule exécution a
    /// lieu par chemin même sous appels concurrents (ex. démarrage, où une trentaine de Service*Local
    /// ouvrent la base en même temps) : les appelants perdants attendent le résultat du gagnant au
    /// lieu de répéter le travail. Aucune invalidation nécessaire : l'état de migration d'un fichier
    /// ne peut changer que par ce code lui-même, jamais pendant la durée de vie du processus.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<bool>> _verificationsParChemin = new();

    /// <summary>Une écriture coupée (plantage, arrêt forcé) laisse un journal « -journal » que SQLite doit rejouer à l'ouverture.
    /// Avec la clé SQLCipher, ce rejeu échoue (SQLITE_READONLY_ROLLBACK, 776 : « attempt to write a readonly database ») et le
    /// poste ne démarre plus. Le rejeu ne fait que recopier les pages d'origine, déjà chiffrées : une connexion sans clé le fait.
    /// La lecture qui suit échoue ensuite (« file is not a database ») ; c'est attendu, seul le rejeu compte.</summary>
    public static void AnnulerEcritureInterrompue(string chemin)
    {
        if (!File.Exists(chemin) || !File.Exists(chemin + "-journal")) return;
        using (var brute = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = chemin }.ConnectionString))
        {
            brute.Open();
            try
            {
                using var commande = brute.CreateCommand();
                commande.CommandText = "PRAGMA schema_version";
                commande.ExecuteScalar();
            }
            catch (SqliteException)
            {
                // attendu : base chiffrée lue sans clé
            }
        }
        SqliteConnection.ClearPool(new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = chemin }.ConnectionString));
    }

    /// <summary>Mode WAL : un écran lit pendant que la synchronisation écrit. En mode DELETE (défaut du fichier chiffré),
    /// la moindre écriture bloquait toutes les lectures jusqu'à 30 s : c'était la cause des onglets figés. Réglage gardé
    /// dans le fichier ; si la base est occupée, on réessaiera au prochain lancement.</summary>
    public static void ActiverLecturesSimultanees(string chemin, string cle)
    {
        try
        {
            using var connexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = chemin, Password = cle, Pooling = false }.ConnectionString);
            connexion.Open();
            using var commande = connexion.CreateCommand();
            commande.CommandText = "PRAGMA journal_mode=WAL";
            commande.ExecuteScalar();
        }
        catch (SqliteException)
        {
            // base occupée : sans gravité, l'ancien mode reste valide
        }
    }

    private static void VerifierUneSeuleFoisParProcessus(string chemin, string cle)
    {
        _ = _verificationsParChemin.GetOrAdd(chemin, _ => new Lazy<bool>(() =>
        {
            AnnulerEcritureInterrompue(chemin);
            ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire(chemin, cle);

            // Travaux 13a / 14a : copie avant tout changement de format, remise si la mise à jour échoue.
            string? copie = null;
            using (var lecture = new GenieSoftLocalDbContext(CreerOptions(chemin, cle)))
            {
                var enAttente = File.Exists(chemin) ? lecture.Database.GetPendingMigrations().ToList() : [];
                if (enAttente.Count > 0)
                {
                    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                    copie = SauvegardeAvantMigration.Copier(chemin, enAttente[^1], DateTime.Now);
                }
            }

            using var contexteVerification = new GenieSoftLocalDbContext(CreerOptions(chemin, cle));

            // Task.Run (2026-10-07, RAPPORT.md §70) : Database.Migrate() peut être invoqué depuis un
            // thread porteur d'un SynchronizationContext capturé (thread UI Avalonia — ConnexionView
            // construit son ConnexionViewModel, donc ouvre la base locale, avant même que la fenêtre
            // principale ait fini de s'afficher). Un rouage interne sync-over-async d'EF Core/du
            // pilote Sqlite qui tenterait de reprendre sur ce contexte capturé resterait bloqué
            // indéfiniment puisque ce même thread attend justement ce rouage — blocage observé en
            // pratique (fenêtre jamais affichée, CPU retombant à 0 % après une brève activité).
            // Exécuter sur un thread du pool (sans SynchronizationContext ambiant) élimine ce risque.
            try
            {
                Task.Run(() => MigrerOuCreer(contexteVerification)).GetAwaiter().GetResult();
            }
            catch (Exception ex) when (copie is not null)
            {
                contexteVerification.Dispose();
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                SauvegardeAvantMigration.Restaurer(copie, chemin);
                throw new MigrationLocaleEchoueeException(ex);
            }

            contexteVerification.Dispose();
            ActiverLecturesSimultanees(chemin, cle);
            return true;
        }, LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }

    /// <summary>Ouvre (ou crée) la base locale au chemin standard de ce
    /// poste — utilisé par tout code qui a besoin d'un accès ponctuel à la
    /// base locale sans configuration particulière (ServiceAuthLocale,
    /// ServiceAuthentification pour la mise en cache du jeton). Chiffrée au
    /// repos depuis RAPPORT.md §28 : résout (ou crée) la clé de ce poste,
    /// migre silencieusement un fichier préexistant encore en clair (créé
    /// par une version antérieure à ce chantier), puis ouvre chiffrée. La
    /// vérification de migration elle-même n'a lieu qu'une fois par
    /// processus (RAPPORT.md §81, voir <see cref="VerifierUneSeuleFoisParProcessus"/>) : les appels
    /// suivants, dans la même exécution de l'application, ouvrent directement un contexte frais sans
    /// repayer ce coût — la granularité « un contexte par opération » (unité de travail EF Core)
    /// reste inchangée, seule la vérification redondante disparaît.</summary>
    public static GenieSoftLocalDbContext OuvrirBaseParDefaut()
    {
        var dossier = DossierDonneesLocal.Resoudre();
        var chemin = Path.Combine(dossier, "geniesoft-local.db");
        ChiffrementBaseLocale.MettreDeCoteBaseSansCle(dossier, chemin);
        var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);

        VerifierUneSeuleFoisParProcessus(chemin, cle);

        return new GenieSoftLocalDbContext(CreerOptions(chemin, cle));
    }

    private static readonly object VerrouMigration = new();

    /// <summary>
    /// Remplace l'ancien duo EnsureCreated()+MigrationsLocales.Appliquer() par
    /// de vraies migrations EF (<see cref="DatabaseFacade.Migrate"/>) —
    /// RAPPORT.md §39.11. EnsureCreated() ne modifiait jamais un fichier déjà
    /// existant, obligeant chaque évolution du modèle à être rattrapée à la
    /// main dans MigrationsLocales.cs ; deux bugs réels de cette session
    /// (colonnes manquantes trouvées indépendamment par deux agents) viennent
    /// exactement de cet oubli-là. Migrate() applique désormais tout
    /// automatiquement, dérivé du modèle — plus d'étape manuelle à écrire.
    ///
    /// Trois cas, selon ce que ce fichier portait déjà avant ce chantier :
    /// - Fichier neuf (aucune table) : Migrate() crée tout depuis la
    ///   migration InitialCreate, qui couvre l'intégralité du modèle actuel.
    /// - Fichier déjà créé par EnsureCreated()+MigrationsLocales (table
    ///   "__EFMigrationsHistory" absente) : MigrationsLocales.Appliquer()
    ///   (gelé, jamais modifié depuis) le rattrape d'abord vers EXACTEMENT
    ///   le modèle actuel, qu'il en soit déjà là (cas le plus courant) ou en
    ///   retard de plusieurs étapes — puis InitialCreate (seule, par son nom,
    ///   jamais "toutes les migrations existantes au moment du pont" : les
    ///   migrations plus récentes qu'InitialCreate doivent rester à
    ///   appliquer normalement) est marquée appliquée sans rejouer son DDL
    ///   (le schéma y est déjà), avant d'appeler Migrate() pour le reste.
    /// - Fichier déjà passé par ce pont lors d'une ouverture précédente
    ///   (table d'historique présente) : Migrate() suffit seul.
    ///
    /// Concurrence (RAPPORT.md §28, ChiffrementBaseLocaleTests — une
    /// trentaine de Service*Local appellent chacun OuvrirBaseParDefaut() au
    /// démarrage, dans le même processus) : verrouillée par
    /// <see cref="VerrouMigration"/> pour tout ce bloc. Migrate() et
    /// MigrationsLocales.Appliquer() se protègent chacun DÉJÀ contre des
    /// appels concurrents MULTI-PROCESSUS (verrou natif __EFMigrationsLock
    /// côté EF, BEGIN IMMEDIATE côté MigrationsLocales), mais la pose de la
    /// ligne d'historique ci-dessous n'a cette garantie que grâce au
    /// try/catch qui la protège (pas de verrou SQLite supplémentaire
    /// possible ici : imbriquerait une transaction dans celle, déjà
    /// ouverte, de MigrationsLocales.Appliquer — SQLite refuse les BEGIN
    /// imbriqués). Le verrou .NET ci-dessous couvre le cas réel déjà
    /// rencontré (même processus) ; le try/catch couvre le cas résiduel
    /// multi-processus. Public pour être testable directement sur un
    /// fichier jetable, même convention que
    /// <see cref="MigrationsLocales.Appliquer"/>.
    /// </summary>
    public static void MigrerOuCreer(GenieSoftLocalDbContext contexte)
    {
        lock (VerrouMigration)
        {
            var connexion = contexte.Database.GetDbConnection();
            var ouverteIci = connexion.State != ConnectionState.Open;
            if (ouverteIci)
            {
                connexion.Open();
            }

            try
            {
                var aDesTables = Convert.ToInt64(ExecuterScalaire(connexion,
                    "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table'")) > 0;
                if (!aDesTables)
                {
                    contexte.Database.Migrate();
                    return;
                }

                var aHistoriqueMigrations = Convert.ToInt64(ExecuterScalaire(connexion,
                    "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '__EFMigrationsHistory'")) > 0;
                if (!aHistoriqueMigrations)
                {
                    MigrationsLocales.Appliquer(contexte);
                    MarquerInitialCreateCommeDejaAppliquee(contexte);
                    MarquerAjoutNiveauClasseSurGrilleTarifaireSiDejaPresente(contexte, connexion);
                    MarquerAjoutLicenceAppareilSiDejaPresente(contexte, connexion);
                    MarquerAjoutEmpreinteSecondaireAppareilSiDejaPresente(contexte, connexion);
                    MarquerAjoutSuspensionEtablissementSiDejaPresente(contexte, connexion);
                    MarquerLogoCarteEnTeteSiDejaPresente(contexte, connexion);
                }

                SupprimerVerrouDeMigrationPerime(connexion);
                contexte.Database.Migrate();
                // Jamais bloquant au démarrage : au pire la période reste locale (créneaux affichés « année entière » ailleurs).
                try { EnfilerPeriodesCreeesParMigration(contexte); }
                catch (DbUpdateException) { contexte.ChangeTracker.Clear(); }
                try { EnfilerAnneesEcheanciersMigrees(contexte); }
                catch (DbUpdateException) { contexte.ChangeTracker.Clear(); }
            }
            finally
            {
                if (ouverteIci)
                {
                    connexion.Close();
                }
            }
        }
    }

    /// <summary>La migration PeriodesEmploiDuTemps crée en SQL brut (donc hors Outbox) la période « Année entière » des créneaux
    /// déjà présents. Pour des créneaux pas encore envoyés, le serveur ne connaît pas cette période : on la met en file (création,
    /// tous champs horodatés) avec le rattachement de ces créneaux. Une seule fois : la période horodatée n'est plus « {} ».</summary>
    public static void EnfilerPeriodesCreeesParMigration(GenieSoftLocalDbContext contexte)
    {
        var enAttente = contexte.ChangementsSortants.Where(c => !c.EstEnvoye && c.NomTable == "creneauedt").Select(c => c.EnregistrementId).ToHashSet();
        if (enAttente.Count == 0) return;
        var creneaux = contexte.CreneauxEdt.Where(c => c.PeriodeEdtId != null).AsEnumerable().Where(c => enAttente.Contains(c.Id)).ToList();
        var ids = creneaux.Select(c => c.PeriodeEdtId!.Value).ToHashSet();
        var periodes = contexte.PeriodesEdt.Where(p => ids.Contains(p.Id) && p.HorodatagesChamps == "{}").ToList();
        if (periodes.Count == 0) return;

        foreach (var periode in periodes)
        {
            contexte.Entry(periode).State = EntityState.Modified; // tous les champs horodatés et mis en file
            foreach (var creneau in creneaux.Where(c => c.PeriodeEdtId == periode.Id))
                contexte.Entry(creneau).Property(c => c.PeriodeEdtId).IsModified = true;
        }

        contexte.SaveChanges();
        // Le serveur ne connaît pas encore la période : c'est une création, pas une modification.
        var ligneIds = periodes.Select(p => p.Id).ToHashSet();
        foreach (var ligne in contexte.ChangementsSortants.Where(c => !c.EstEnvoye && c.NomTable == "periodeedt").AsEnumerable().Where(c => ligneIds.Contains(c.EnregistrementId)))
            contexte.Entry(ligne).Property(l => l.TypeOperation).CurrentValue = "Creation";
        contexte.SaveChanges();
    }

    /// <summary>La migration EcheancierAnneeScolaire (RAPPORT.md §153) remplit l'année en SQL brut, donc hors Outbox. Un échéancier dont la
    /// création attend encore l'envoi part sans année : le serveur poserait l'année active, pas forcément celle trouvée ici. On met donc
    /// en file la valeur migrée (champ horodaté). Une seule fois : ensuite le champ est horodaté.</summary>
    public static void EnfilerAnneesEcheanciersMigrees(GenieSoftLocalDbContext contexte)
    {
        var enAttente = contexte.ChangementsSortants.Where(c => !c.EstEnvoye && c.NomTable == "echeancier").Select(c => c.EnregistrementId).ToHashSet();
        if (enAttente.Count == 0) return;
        var echeanciers = contexte.Echeanciers.Where(e => e.AnneeScolaireId != null).AsEnumerable()
            .Where(e => enAttente.Contains(e.Id) && !e.ObtenirHorodatagesChamps().ContainsKey(nameof(Echeancier.AnneeScolaireId))).ToList();
        if (echeanciers.Count == 0) return;

        foreach (var echeancier in echeanciers)
            contexte.Entry(echeancier).Property(e => e.AnneeScolaireId).IsModified = true;
        contexte.SaveChanges();
    }

    /// <summary>Pose la ligne __EFMigrationsHistory d'InitialCreate SANS
    /// exécuter son Up() (le schéma qu'elle créerait existe déjà, posé par
    /// MigrationsLocales juste avant) — pattern standard EF Core pour
    /// adopter de vraies migrations sur une base déjà peuplée autrement.
    /// Ne cible JAMAIS que "InitialCreate" par son nom (jamais "la seule
    /// migration existante à cet instant") : voir le commentaire de
    /// MigrerOuCreer sur pourquoi des migrations plus récentes doivent
    /// rester à la charge du Migrate() qui suit.</summary>
    private static void MarquerInitialCreateCommeDejaAppliquee(GenieSoftLocalDbContext contexte)
    {
        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();

        historique.CreateIfNotExists();

        var migrationInitiale = migrations.Migrations.Keys.Single(id => id.EndsWith("_InitialCreate", StringComparison.Ordinal));
        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationInitiale, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Un autre appel concurrent (même poste, plusieurs Service*Local
            // ouvrant la base en même temps au démarrage) a déjà posé cette
            // ligne entre notre vérification et notre insertion — la clé
            // primaire (MigrationId) refuse le doublon. L'état visé (la
            // ligne existe) est déjà atteint, rien d'autre à faire.
        }
    }

    /// <summary>RAPPORT.md §74 : cas découvert en testant une base très ancienne,
    /// jamais rattrapée, dont la table grille_tarifaire n'existe pas encore
    /// (antérieure à son introduction, Étape 5 de MigrationsLocales). Contrairement
    /// à InitialCreate, CreerTableSiAbsente ne fige PAS le schéma de la table au
    /// moment de l'Étape : elle génère son script depuis le modèle COURANT
    /// (contexte.Database.GenerateCreateScript(), voir MigrationsLocales.Appliquer) —
    /// donc grille_tarifaire est alors créée directement avec niveau_classe_id,
    /// son index unique incluant déjà la colonne, et sa FK. AjoutNiveauClasseSurGrilleTarifaire
    /// (datée après InitialCreate, donc toujours rejouée par le Migrate() qui suit)
    /// tenterait alors de recréer ce qui existe déjà et planterait ("no such index"
    /// en Debug, aurait planté différemment en Release). Même pont que
    /// MarquerInitialCreateCommeDejaAppliquee, mais conditionné à la présence réelle
    /// de la colonne plutôt qu'inconditionnel : une base qui avait déjà grille_tarifaire
    /// SANS niveau_classe_id (cas le plus courant, couvert par
    /// Fichier_ancien_deja_a_jour_est_adopte_sans_rejouer_de_ddl) doit, elle, toujours
    /// passer par cette migration normalement.</summary>
    private static void MarquerAjoutNiveauClasseSurGrilleTarifaireSiDejaPresente(GenieSoftLocalDbContext contexte, System.Data.Common.DbConnection connexion)
    {
        var colonnePresente = Convert.ToInt64(ExecuterScalaire(connexion,
            "SELECT COUNT(*) FROM pragma_table_info('grille_tarifaire') WHERE name = 'niveau_classe_id'")) > 0;
        if (!colonnePresente)
        {
            return;
        }

        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationId = migrations.Migrations.Keys.Single(id => id.EndsWith("_AjoutNiveauClasseSurGrilleTarifaire", StringComparison.Ordinal));

        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationId, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Même cas de concurrence que MarquerInitialCreateCommeDejaAppliquee.
        }
    }

    /// <summary>Même pont qu'AjoutNiveauClasseSurGrilleTarifaire (ci-dessus), même cause : une
    /// base ancienne en retard, jamais rattrapée, dont la table etablissement n'existe pas encore
    /// (antérieure à Etape6 de MigrationsLocales) la reçoit via CreerTableSiAbsente depuis le
    /// modèle COURANT — donc déjà avec max_appareils. AjoutLicenceAppareil (datée après
    /// InitialCreate, donc toujours rejouée par le Migrate() qui suit) tenterait alors de recréer
    /// cette colonne et planterait ("duplicate column name: max_appareils"). Corrigé une première
    /// fois le 2026-10-13 (Important #1 de la revue finale) en conditionnant le rattrapage
    /// d'appareil à la présence de max_appareils sur etablissement — puis à nouveau le même jour
    /// (Important #2 de la 2e revue finale) : cette condition elle-même pouvait être fausse alors
    /// qu'appareil, LUI, était déjà complet — exactement la fenêtre inverse de celle visée par le
    /// premier correctif. Une base dont "etablissement" a été posée par un ancien Etape6 (donc
    /// SANS max_appareils, colonne posée seulement par cette migration-ci) alors qu'"appareil"
    /// n'existe pas encore du tout reçoit "appareil" via Etape15 (CreerTableSiAbsente, modèle
    /// COURANT) — donc déjà avec les 8 colonnes de licence — tandis qu'Etape6 ne touche PAS à
    /// "etablissement" puisqu'elle existe déjà (CreerTableSiAbsente ne rajoute jamais de colonne
    /// à une table existante). L'ancienne garde conditionnelle renvoyait alors tôt SANS rien
    /// patcher ni marquer la migration appliquée, et Migrate() la rejouait pour de vrai :
    /// "duplicate column name" sur appareil. Par construction, au moment où cette méthode
    /// s'exécute, MigrationsLocales.Appliquer (Etape15 pour appareil, Etape6 pour etablissement)
    /// vient TOUJOURS de tourner juste avant (voir MigrerOuCreer) — les deux tables sont donc
    /// TOUJOURS déjà présentes, dans un sens ou dans l'autre. Il n'y a donc plus de raison de
    /// conditionner quoi que ce soit : chaque colonne manquante (sur l'une OU l'autre table) est
    /// patchée inconditionnellement (chaque vérification pragma_table_info reste individuellement
    /// idempotente), puis la migration est TOUJOURS marquée appliquée.</summary>
    private static void MarquerAjoutLicenceAppareilSiDejaPresente(GenieSoftLocalDbContext contexte, System.Data.Common.DbConnection connexion)
    {
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "max_appareils", "INTEGER NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "empreinte_materielle", "TEXT NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "statut_licence", "TEXT NOT NULL DEFAULT 'Autorise'");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "date_debut_attente", "TEXT NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "date_validation", "TEXT NULL");

        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationId = migrations.Migrations.Keys.Single(id => id.EndsWith("_AjoutLicenceAppareil", StringComparison.Ordinal));

        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationId, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Même cas de concurrence que MarquerInitialCreateCommeDejaAppliquee.
        }
    }

    /// <summary>Généralisation d'AjouterColonneAppareilSiAbsente (nom d'origine, avant le
    /// correctif de la 2e revue finale du 2026-10-13) : même logique idempotente par
    /// pragma_table_info, mais paramétrée sur la table plutôt que figée sur "appareil" — les
    /// deux garde-fous ci-dessous patchent désormais aussi "etablissement".</summary>
    private static void AjouterColonneSiAbsenteGenerique(System.Data.Common.DbConnection connexion, string table, string colonne, string definitionSql)
    {
        var presente = Convert.ToInt64(ExecuterScalaire(connexion,
            $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{colonne}'")) > 0;
        if (!presente)
        {
            ExecuterScalaire(connexion, $"ALTER TABLE \"{table}\" ADD COLUMN \"{colonne}\" {definitionSql}");
        }
    }

    /// <summary>Même pont que MarquerAjoutLicenceAppareilSiDejaPresente juste au-dessus, pour
    /// la migration suivante — et même correctif de la 2e revue finale (2026-10-13) : la
    /// garde était déjà conditionnée à la présence d'empreinte_secondaire sur "appareil", mais
    /// "appareil" est garanti présent (Etape15 vient de tourner) au moment où cette méthode
    /// s'exécute, donc le patch des 4 colonnes secondaires et la pose de l'historique sont
    /// désormais inconditionnels eux aussi, par cohérence avec MarquerAjoutLicenceAppareilSiDejaPresente.</summary>
    private static void MarquerAjoutEmpreinteSecondaireAppareilSiDejaPresente(GenieSoftLocalDbContext contexte, System.Data.Common.DbConnection connexion)
    {
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "empreinte_secondaire", "TEXT NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "statut_secondaire", "TEXT NOT NULL DEFAULT 'EnAttente'");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "date_debut_attente_secondaire", "TEXT NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "appareil", "date_validation_secondaire", "TEXT NULL");

        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationId = migrations.Migrations.Keys.Single(id => id.EndsWith("_AjoutEmpreinteSecondaireAppareil", StringComparison.Ordinal));

        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationId, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Même cas de concurrence que MarquerInitialCreateCommeDejaAppliquee.
        }
    }

    /// <summary>Même pont que les gardes licence-appareil ci-dessus : une base
    /// ancienne en retard, jamais rattrapée, a déjà etablissement (créée par Etape6)
    /// mais pas forcément avec les 3 colonnes de suspension si cette base a été
    /// rattrapée avant l'introduction de ce chantier. Patch colonne par colonne
    /// (idempotent), puis marque toujours la migration appliquée.</summary>
    private static void MarquerAjoutSuspensionEtablissementSiDejaPresente(GenieSoftLocalDbContext contexte, System.Data.Common.DbConnection connexion)
    {
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "est_suspendu", "INTEGER NOT NULL DEFAULT 0");
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "motif_suspension", "TEXT NULL");
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "date_suspension", "TEXT NULL");

        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationId = migrations.Migrations.Keys.Single(id => id.EndsWith("_AjoutSuspensionEtablissement", StringComparison.Ordinal));

        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationId, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Même cas de concurrence que MarquerInitialCreateCommeDejaAppliquee.
        }
    }

    /// <summary>Même pont que la suspension : "etablissement" créée par Etape6 depuis le modèle
    /// COURANT a déjà logo_carte_en_tete, que LogoCarteEnTete rajouterait (« duplicate column »).</summary>
    private static void MarquerLogoCarteEnTeteSiDejaPresente(GenieSoftLocalDbContext contexte, System.Data.Common.DbConnection connexion)
    {
        AjouterColonneSiAbsenteGenerique(connexion, "etablissement", "logo_carte_en_tete", "INTEGER NOT NULL DEFAULT 0");

        var fournisseur = ((IInfrastructure<IServiceProvider>)contexte).Instance;
        var historique = fournisseur.GetRequiredService<IHistoryRepository>();
        var migrations = fournisseur.GetRequiredService<IMigrationsAssembly>();
        var migrationId = migrations.Migrations.Keys.Single(id => id.EndsWith("_LogoCarteEnTete", StringComparison.Ordinal));

        try
        {
            contexte.Database.ExecuteSqlRaw(historique.GetInsertScript(new HistoryRow(migrationId, "10.0.12")));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT
        {
            // Même cas de concurrence que MarquerInitialCreateCommeDejaAppliquee.
        }
    }

    private static object? ExecuterScalaire(System.Data.Common.DbConnection connexion, string sql)
    {
        using var commande = connexion.CreateCommand();
        commande.CommandText = sql;
        return commande.ExecuteScalar();
    }

    /// <summary>Durée au-delà de laquelle une ligne de __EFMigrationsLock (EF Core,
    /// SqliteHistoryRepository.AcquireDatabaseLock) ne peut plus être qu'orpheline :
    /// aucune migration réelle de ce schéma ne prend plus de quelques secondes.</summary>
    private static readonly TimeSpan SeuilVerrouMigrationPerime = TimeSpan.FromMinutes(5);

    /// <summary>Lève un verrou de migration orphelin (2026-10-08, RAPPORT.md §70) : si un
    /// lancement précédent a été interrompu brutalement (kill -9, crash, coupure de courant)
    /// entre la pose de la ligne Id=1 de "__EFMigrationsLock" et sa levée, celle-ci reste en
    /// base indéfiniment — <c>AcquireDatabaseLock()</c> (EF Core) retente alors son
    /// <c>INSERT OR IGNORE</c> en boucle, avec un délai croissant jusqu'à 1 minute, SANS
    /// JAMAIS aboutir : <c>Migrate()</c> ne revient alors jamais. Observé en pratique :
    /// l'écran de démarrage forcé sur Connexion (§70) l'appelle avant même que la fenêtre
    /// principale ait fini de s'afficher, ce qui bloquait littéralement le lancement de
    /// l'application. Supprimer une ligne plus vieille que <see cref="SeuilVerrouMigrationPerime"/>
    /// avant Migrate() ne peut casser un verrou légitime : aucune migration de ce schéma
    /// n'approche cette durée, même sur le poste le plus lent.</summary>
    private static void SupprimerVerrouDeMigrationPerime(System.Data.Common.DbConnection connexion)
    {
        var aTableVerrou = Convert.ToInt64(ExecuterScalaire(connexion,
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '__EFMigrationsLock'")) > 0;
        if (!aTableVerrou)
        {
            return;
        }

        using var commande = connexion.CreateCommand();
        commande.CommandText = "DELETE FROM \"__EFMigrationsLock\" WHERE \"Timestamp\" < @seuil;";
        var parametre = commande.CreateParameter();
        parametre.ParameterName = "@seuil";
        parametre.Value = (DateTimeOffset.UtcNow - SeuilVerrouMigrationPerime).ToString("O");
        commande.Parameters.Add(parametre);
        commande.ExecuteNonQuery();
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // HorodatageChampsInterceptor DOIT être enregistré avant
        // OutboxSaveChangesInterceptor : celui-ci lit les horodatages que
        // celui-là vient de mettre à jour, dans le même SavingChanges.
        optionsBuilder.AddInterceptors(new VerrouAnneeSaveChangesInterceptor(), new HorodatageChampsInterceptor(), new OutboxSaveChangesInterceptor());
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new EtablissementConfiguration());
        modelBuilder.ApplyConfiguration(new EleveConfiguration());
        modelBuilder.ApplyConfiguration(new UtilisateurConfiguration());
        modelBuilder.ApplyConfiguration(new RoleConfiguration());
        modelBuilder.ApplyConfiguration(new PermissionConfiguration());
        modelBuilder.ApplyConfiguration(new UtilisateurRoleConfiguration());
        modelBuilder.ApplyConfiguration(new RolePermissionConfiguration());
        modelBuilder.ApplyConfiguration(new AnneeScolaireConfiguration());
        modelBuilder.ApplyConfiguration(new TypeFiliereConfiguration());
        modelBuilder.ApplyConfiguration(new FiliereConfiguration());
        modelBuilder.ApplyConfiguration(new StatutEnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new EnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new MatiereConfiguration());
        modelBuilder.ApplyConfiguration(new NiveauClasseConfiguration());
        modelBuilder.ApplyConfiguration(new ClasseConfiguration());
        modelBuilder.ApplyConfiguration(new AffectationEnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new EnseignantMatiereConfiguration());
        modelBuilder.ApplyConfiguration(new EtablissementCycleActifConfiguration());
        modelBuilder.ApplyConfiguration(new StatutEleveConfiguration());
        modelBuilder.ApplyConfiguration(new InscriptionConfiguration());
        modelBuilder.ApplyConfiguration(new TuteurConfiguration());
        modelBuilder.ApplyConfiguration(new EleveTuteurConfiguration());
        modelBuilder.ApplyConfiguration(new TypeDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentEleveConfiguration());
        modelBuilder.ApplyConfiguration(new HistoriqueScolaireConfiguration());
        modelBuilder.ApplyConfiguration(new HistoriqueStatutEleveConfiguration());
        modelBuilder.ApplyConfiguration(new MotifAbsenceConfiguration());
        modelBuilder.ApplyConfiguration(new PresenceConfiguration());
        modelBuilder.ApplyConfiguration(new HistoriquePresenceConfiguration());
        modelBuilder.ApplyConfiguration(new AutorisationSortieConfiguration());
        modelBuilder.ApplyConfiguration(new AlerteAbsenceConfiguration());
        modelBuilder.ApplyConfiguration(new AcceptationConditionsConfiguration());
        modelBuilder.ApplyConfiguration(new TypeIncidentConfiguration());
        modelBuilder.ApplyConfiguration(new IncidentDisciplinaireConfiguration());
        modelBuilder.ApplyConfiguration(new TypeSanctionConfiguration());
        modelBuilder.ApplyConfiguration(new SanctionConfiguration());
        modelBuilder.ApplyConfiguration(new StageConfiguration());
        modelBuilder.ApplyConfiguration(new EtablissementTypeEnseignementActifConfiguration());
        modelBuilder.ApplyConfiguration(new PeriodeNotationConfiguration());
        modelBuilder.ApplyConfiguration(new CoefficientMatiereConfiguration());
        modelBuilder.ApplyConfiguration(new BaremeNotationConfiguration());
        modelBuilder.ApplyConfiguration(new TypeEvaluationConfiguration());
        modelBuilder.ApplyConfiguration(new EvaluationConfiguration());
        modelBuilder.ApplyConfiguration(new NoteConfiguration());
        modelBuilder.ApplyConfiguration(new JournalAuditNotesConfiguration());
        modelBuilder.ApplyConfiguration(new SynthesePeriodeEleveConfiguration());
        modelBuilder.ApplyConfiguration(new TypeFraisConfiguration());
        modelBuilder.ApplyConfiguration(new PeriodeFraisConfiguration());
        modelBuilder.ApplyConfiguration(new ModePaiementConfiguration());
        modelBuilder.ApplyConfiguration(new EcheancierConfiguration());
        modelBuilder.ApplyConfiguration(new GrilleTarifaireConfiguration());
        modelBuilder.ApplyConfiguration(new RecuConfiguration());
        modelBuilder.ApplyConfiguration(new PaiementConfiguration());
        modelBuilder.ApplyConfiguration(new CategorieDepenseConfiguration());
        modelBuilder.ApplyConfiguration(new DepenseConfiguration());
        modelBuilder.ApplyConfiguration(new RemunerationEnseignantConfiguration());
        modelBuilder.ApplyConfiguration(new SyntheseFinanciereEleveConfiguration());
        modelBuilder.ApplyConfiguration(new GabaritBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new BulletinConfiguration());
        modelBuilder.ApplyConfiguration(new LigneBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new SyntheseBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new AppreciationMatiereConfiguration());
        modelBuilder.ApplyConfiguration(new DecisionConseilClasseConfiguration());
        modelBuilder.ApplyConfiguration(new PeriodeEdtConfiguration());
        modelBuilder.ApplyConfiguration(new CreneauEdtConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentGenereConfiguration());
        modelBuilder.ApplyConfiguration(new CarteScolaireConfiguration());
        modelBuilder.ApplyConfiguration(new VisuelOfficielConfiguration());
        modelBuilder.ApplyConfiguration(new PhotoEleveConfiguration());
        modelBuilder.ApplyConfiguration(new RemboursementConfiguration());
        modelBuilder.ApplyConfiguration(new EcheanceFraisConfiguration());
        modelBuilder.ApplyConfiguration(new ClasseExclueFraisConfiguration());
        modelBuilder.ApplyConfiguration(new JournalAuditConfiguration());
        modelBuilder.ApplyConfiguration(new JournalSynchronisationConfiguration());
        modelBuilder.ApplyConfiguration(new JournalConflitConfiguration());
        modelBuilder.ApplyConfiguration(new AppareilConfiguration());
        modelBuilder.ApplyConfiguration(new SessionExamenConfiguration());
        modelBuilder.ApplyConfiguration(new CandidatExamenConfiguration());
        modelBuilder.Entity<ChangementSortant>(builder =>
        {
            builder.ToTable("changement_sortant");
            builder.HasKey(c => c.Id);
            builder.Property(c => c.NomTable).IsRequired();
            builder.Property(c => c.TypeOperation).IsRequired();
            builder.Property(c => c.ChampsJson).IsRequired();
            builder.Property(c => c.HorodatagesChampsJson).IsRequired();
            builder.Property(c => c.DateEnregistrement).IsRequired();
            builder.Property(c => c.EstEnvoye).IsRequired();
            builder.Property(c => c.NbTentatives).IsRequired().HasDefaultValue(0);
            builder.Property(c => c.EnQuarantaine).IsRequired().HasDefaultValue(false);
            // Travail 11b : AuteurId dans l'index, pour que le compteur « autres comptes » de la barre (à chaque écran)
            // lise l'index seul : 3,7 s → quelques ms sur 64 000 changements en attente.
            builder.HasIndex(c => new { c.EstEnvoye, c.EnQuarantaine, c.AuteurId })
                .HasDatabaseName("IX_changement_sortant_EstEnvoye_EnQuarantaine_AuteurId");
        });
        modelBuilder.Entity<ParametreLocal>(builder =>
        {
            builder.ToTable("parametre_local");
            builder.HasKey(p => p.Cle);
            builder.Property(p => p.Valeur).IsRequired();
        });
        modelBuilder.Entity<SessionAuthentificationLocale>(builder =>
        {
            builder.ToTable("session_authentification_locale");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.Jeton).IsRequired();
            builder.Property(s => s.DateExpiration).IsRequired();
            builder.Property(s => s.EtablissementId).IsRequired();
            builder.Property(s => s.UtilisateurId).IsRequired();
        });
        base.OnModelCreating(modelBuilder);
    }
}
