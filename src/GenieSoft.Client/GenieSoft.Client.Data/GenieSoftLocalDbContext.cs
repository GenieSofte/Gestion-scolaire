using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Base locale SQLite du client Avalonia — miroir du DbContext serveur
/// pour la seule entité Eleve à ce stade (feuille de route de
/// synchronisation, étape 2). Réutilise EleveConfiguration ET
/// HorodatageChampsInterceptor tels quels depuis GenieSoft.Persistence.Commun :
/// c'est le MÊME code de mapping et le MÊME mécanisme de suivi des
/// changements que côté serveur.
/// </summary>
public sealed class GenieSoftLocalDbContext : DbContext
{
    public DbSet<Eleve> Eleves => Set<Eleve>();
    public DbSet<ChangementSortant> ChangementsSortants => Set<ChangementSortant>();

    public GenieSoftLocalDbContext(DbContextOptions<GenieSoftLocalDbContext> options) : base(options)
    {
    }

    /// <summary>Construit les options pour ouvrir (ou créer) la base locale
    /// au chemin de fichier donné. Désactive l'application des clés
    /// étrangères SQLite (activées par défaut par le fournisseur) : cette
    /// base locale ne porte à ce stade qu'un sous-ensemble du graphe
    /// relationnel (Eleve seul — la généralisation aux autres entités est
    /// l'étape 6 de la feuille de route de synchronisation), les tables
    /// parentes (Etablissement, StatutEleve) ne sont jamais peuplées ici :
    /// l'intégrité référentielle complète reste la responsabilité du
    /// serveur, pas de ce cache local partiel.</summary>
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
