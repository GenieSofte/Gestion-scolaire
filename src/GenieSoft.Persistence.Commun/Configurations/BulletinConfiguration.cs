using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class BulletinConfiguration : IEntityTypeConfiguration<Bulletin>
{
    public void Configure(EntityTypeBuilder<Bulletin> builder)
    {
        builder.ToTable("bulletin");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("bulletin_id");
        builder.Property(b => b.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(b => b.InscriptionId).HasColumnName("inscription_id").IsRequired();
        builder.Property(b => b.PeriodeId).HasColumnName("periode_id").IsRequired();
        builder.Property(b => b.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(b => b.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(b => b.Version).HasColumnName("version").IsRequired();
        builder.Property(b => b.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(b => b.CheminFichier).HasColumnName("chemin_fichier");
        builder.Property(b => b.GenerePar).HasColumnName("genere_par");
        builder.Property(b => b.GabaritBulletinId).HasColumnName("gabarit_bulletin_id");
        builder.Property(b => b.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(b => b.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(b => new { b.EtablissementId, b.EleveId, b.PeriodeId });
        builder.HasIndex(b => new { b.InscriptionId, b.PeriodeId, b.Version }).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(b => b.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Inscription>().WithMany().HasForeignKey(b => b.InscriptionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeNotation>().WithMany().HasForeignKey(b => b.PeriodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(b => b.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(b => b.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(b => b.GenerePar).OnDelete(DeleteBehavior.SetNull);
        // Posée par une migration séparée de celle qui introduit la colonne elle-même
        // (AjoutGabaritBulletinIdFk, après AjoutGabaritBulletinIdEtGabaritsSystemeBulletin) : sur
        // SQLite, ajouter une FK à une table existante force un rebuild de table, qui a besoin de
        // désactiver PRAGMA foreign_keys — une opération non transactionnelle qu'EF Core refuse de
        // mélanger avec les InsertData (transactionnels) de la migration précédente dans UNE même
        // migration ("cannot be executed in a transaction", RelationalEventId.
        // NonTransactionalMigrationOperationWarning) ; constaté concrètement sur une base locale
        // très ancienne jamais rattrapée (MigrationsLocales.Etape16), où ce mélange faisait échouer
        // Migrate() avec "no such table: main.utilisateur" (la FK vers une autre table absente sur
        // cette base synthétique, révélée seulement par le rebuild forcé).
        builder.HasOne<GabaritBulletin>().WithMany().HasForeignKey(b => b.GabaritBulletinId).OnDelete(DeleteBehavior.SetNull);
    }
}
