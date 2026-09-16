using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Base locale SQLite du client Avalonia — miroir du DbContext serveur
/// pour Eleve, les 5 entités d'authentification (Utilisateur, Role,
/// Permission, UtilisateurRole, RolePermission) et les 11 entités de
/// structure scolaire (AnneeScolaire, TypeFiliere, Filiere,
/// StatutEnseignant, Enseignant, Matiere, NiveauClasse, Classe,
/// AffectationEnseignant, EtablissementCycleActif, StatutEleve — feuille
/// de route de synchronisation, étape 5). Réutilise leurs configurations ET
/// HorodatageChampsInterceptor tels quels depuis GenieSoft.Persistence.Commun :
/// c'est le MÊME code de mapping et le MÊME mécanisme de suivi des
/// changements que côté serveur.
/// </summary>
public sealed class GenieSoftLocalDbContext : DbContext
{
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
    public DbSet<ChangementSortant> ChangementsSortants => Set<ChangementSortant>();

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
    /// relationnel (Eleve, les 5 entités d'authentification et les 11
    /// entités de structure scolaire — la généralisation au reste du
    /// graphe est une étape ultérieure de la feuille de route de
    /// synchronisation), la table parente Etablissement n'est jamais
    /// peuplée ici : l'intégrité référentielle complète reste la
    /// responsabilité du serveur, pas de ce cache local partiel.</summary>
    public static DbContextOptions<GenieSoftLocalDbContext> CreerOptions(string cheminFichier) =>
        new DbContextOptionsBuilder<GenieSoftLocalDbContext>()
            .UseSqlite($"Data Source={cheminFichier};Foreign Keys=False")
            .Options;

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
        });
        base.OnModelCreating(modelBuilder);
    }
}
