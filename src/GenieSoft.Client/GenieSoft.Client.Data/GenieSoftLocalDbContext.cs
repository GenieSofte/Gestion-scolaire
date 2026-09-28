using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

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
public sealed class GenieSoftLocalDbContext : DbContext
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
    public DbSet<AutorisationSortie> AutorisationsSortie => Set<AutorisationSortie>();
    public DbSet<AlerteAbsence> AlertesAbsence => Set<AlerteAbsence>();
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
    public DbSet<SyntheseFinanciereEleve> SynthesesFinancieresEleve => Set<SyntheseFinanciereEleve>();
    public DbSet<GabaritBulletin> GabaritsBulletin => Set<GabaritBulletin>();
    public DbSet<Bulletin> Bulletins => Set<Bulletin>();
    public DbSet<LigneBulletin> LignesBulletin => Set<LigneBulletin>();
    public DbSet<SyntheseBulletin> SynthesesBulletin => Set<SyntheseBulletin>();
    public DbSet<CreneauEdt> CreneauxEdt => Set<CreneauEdt>();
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

    /// <summary>Ouvre (ou crée) la base locale au chemin standard de ce
    /// poste — utilisé par tout code qui a besoin d'un accès ponctuel à la
    /// base locale sans configuration particulière (ServiceAuthLocale,
    /// ServiceAuthentification pour la mise en cache du jeton). Chiffrée au
    /// repos depuis RAPPORT.md §28 : résout (ou crée) la clé de ce poste,
    /// migre silencieusement un fichier préexistant encore en clair (créé
    /// par une version antérieure à ce chantier), puis ouvre chiffrée.</summary>
    public static GenieSoftLocalDbContext OuvrirBaseParDefaut()
    {
        var dossier = DossierDonneesLocal.Resoudre();
        var chemin = Path.Combine(dossier, "geniesoft-local.db");
        var cle = ChiffrementBaseLocale.ObtenirOuCreerCle(dossier);
        ChiffrementBaseLocale.MigrerVersChiffreSiNecessaire(chemin, cle);

        var contexte = new GenieSoftLocalDbContext(CreerOptions(chemin, cle));
        contexte.Database.EnsureCreated();
        MigrationsLocales.Appliquer(contexte);
        return contexte;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // HorodatageChampsInterceptor DOIT être enregistré avant
        // OutboxSaveChangesInterceptor : celui-ci lit les horodatages que
        // celui-là vient de mettre à jour, dans le même SavingChanges.
        optionsBuilder.AddInterceptors(new HorodatageChampsInterceptor(), new OutboxSaveChangesInterceptor());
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
        modelBuilder.ApplyConfiguration(new AutorisationSortieConfiguration());
        modelBuilder.ApplyConfiguration(new AlerteAbsenceConfiguration());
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
        modelBuilder.ApplyConfiguration(new SyntheseFinanciereEleveConfiguration());
        modelBuilder.ApplyConfiguration(new GabaritBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new BulletinConfiguration());
        modelBuilder.ApplyConfiguration(new LigneBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new SyntheseBulletinConfiguration());
        modelBuilder.ApplyConfiguration(new CreneauEdtConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentGenereConfiguration());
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
            builder.HasIndex(c => new { c.EstEnvoye, c.EnQuarantaine })
                .HasDatabaseName("IX_changement_sortant_EstEnvoye_EnQuarantaine");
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
