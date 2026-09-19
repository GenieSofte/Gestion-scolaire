using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class LigneBulletinConfiguration : IEntityTypeConfiguration<LigneBulletin>
{
    public void Configure(EntityTypeBuilder<LigneBulletin> builder)
    {
        builder.ToTable("ligne_bulletin");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).HasColumnName("ligne_id");
        builder.Property(l => l.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(l => l.BulletinId).HasColumnName("bulletin_id").IsRequired();
        builder.Property(l => l.MatiereId).HasColumnName("matiere_id");
        builder.Property(l => l.NomMatiere).HasColumnName("nom_matiere").IsRequired().HasMaxLength(150);
        builder.Property(l => l.Coefficient).HasColumnName("coefficient").HasColumnType("decimal(5,2)");
        builder.Property(l => l.NomEnseignant).HasColumnName("nom_enseignant").HasMaxLength(200);
        builder.Property(l => l.MoyenneEleve).HasColumnName("moyenne_eleve").HasColumnType("decimal(5,2)");
        builder.Property(l => l.MoyenneClasse).HasColumnName("moyenne_classe").HasColumnType("decimal(5,2)");
        builder.Property(l => l.RangMatiere).HasColumnName("rang_matiere");
        builder.Property(l => l.Appreciation).HasColumnName("appreciation").HasMaxLength(500);
        builder.Property(l => l.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(l => l.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(l => l.BulletinId);

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(l => l.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Bulletin>().WithMany().HasForeignKey(l => l.BulletinId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(l => l.MatiereId).OnDelete(DeleteBehavior.SetNull);
    }
}
