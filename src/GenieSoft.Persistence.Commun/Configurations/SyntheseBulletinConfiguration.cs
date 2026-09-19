using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class SyntheseBulletinConfiguration : IEntityTypeConfiguration<SyntheseBulletin>
{
    public void Configure(EntityTypeBuilder<SyntheseBulletin> builder)
    {
        builder.ToTable("synthese_bulletin");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("synthese_bulletin_id");
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(s => s.BulletinId).HasColumnName("bulletin_id").IsRequired();
        builder.Property(s => s.MoyenneGenerale).HasColumnName("moyenne_generale").HasColumnType("decimal(5,2)");
        builder.Property(s => s.MoyenneClasse).HasColumnName("moyenne_classe").HasColumnType("decimal(5,2)");
        builder.Property(s => s.Rang).HasColumnName("rang");
        builder.Property(s => s.EffectifClasse).HasColumnName("effectif_classe");
        builder.Property(s => s.CommentaireDirection).HasColumnName("commentaire_direction").HasMaxLength(1000);
        builder.Property(s => s.Decision).HasColumnName("decision").HasMaxLength(500);
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(s => s.BulletinId).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Bulletin>().WithMany().HasForeignKey(s => s.BulletinId).OnDelete(DeleteBehavior.Restrict);
    }
}
