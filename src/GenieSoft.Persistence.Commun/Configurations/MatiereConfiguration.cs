using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class MatiereConfiguration : IEntityTypeConfiguration<Matiere>
{
    public void Configure(EntityTypeBuilder<Matiere> builder)
    {
        builder.ToTable("matiere");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("matiere_id");
        builder.Property(m => m.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(m => m.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(m => m.Code).HasColumnName("code").HasMaxLength(30);
        builder.Property(m => m.OrdreBulletin).HasColumnName("ordre_bulletin").IsRequired().HasDefaultValue(0);
        builder.Property(m => m.GroupeBulletin).HasColumnName("groupe_bulletin").HasMaxLength(Matiere.LongueurGroupeBulletinMax);
        builder.Property(m => m.Nature).HasColumnName("nature").HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(NatureMatiere.Normale);
        builder.Property(m => m.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(m => m.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(m => m.EtablissementId);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(m => m.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
