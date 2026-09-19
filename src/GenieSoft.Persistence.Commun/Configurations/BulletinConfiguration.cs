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
    }
}
