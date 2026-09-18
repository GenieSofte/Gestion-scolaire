using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class PeriodeFraisConfiguration : IEntityTypeConfiguration<PeriodeFrais>
{
    public void Configure(EntityTypeBuilder<PeriodeFrais> builder)
    {
        builder.ToTable("periode_frais");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("periode_frais_id");
        builder.Property(p => p.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(p => p.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(150);
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(p => p.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
